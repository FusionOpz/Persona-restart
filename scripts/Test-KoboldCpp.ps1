<#
.SYNOPSIS
    Verifies the capabilities of a locally running, externally managed KoboldCpp instance (P0 checklist).

.DESCRIPTION
    By default performs read-only probes only:
      GET /api/extra/version, GET /v1/models, GET /sdapi/v1/sd-models
    With -IncludeGeneration it also sends small real requests (uses the GPU):
      POST /v1/chat/completions (non-streaming and streaming)
      POST /sdapi/v1/txt2img, POST /sdapi/v1/img2img and POST /v1/images/edits (256x256, few steps)
    Reference-conditioned generation passes if either img2img or the edits endpoint returns an image.
    Generated images are written to artifacts/provider-checks/ (git-ignored) for visual inspection.

    Run it against loopback/private endpoints only. KoboldCpp's --password does not protect image endpoints.

.EXAMPLE
    pwsh ./scripts/Test-KoboldCpp.ps1
.EXAMPLE
    pwsh ./scripts/Test-KoboldCpp.ps1 -BaseUrl http://127.0.0.1:5001/ -IncludeGeneration
#>
[CmdletBinding()]
param(
    [Uri]$BaseUrl = 'http://127.0.0.1:5001/',

    [string]$ApiKey = $env:PERSONA_KOBOLDCPP_API_KEY,

    [switch]$IncludeGeneration,

    [int]$TimeoutSec = 300
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http

if (-not $BaseUrl.AbsoluteUri.EndsWith('/')) {
    $BaseUrl = [Uri]::new($BaseUrl.AbsoluteUri + '/')
}

$results = [System.Collections.Generic.List[object]]::new()
$headers = @{}
if ($ApiKey) {
    $headers['Authorization'] = "Bearer $ApiKey"
}

$outputDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts/provider-checks'

function Add-Result([string]$Check, [string]$Status, [string]$Detail) {
    $results.Add([pscustomobject]@{ Check = $Check; Status = $Status; Detail = $Detail })
}

function Invoke-Kobold([string]$Method, [string]$Path, $Body = $null) {
    $request = @{
        Method     = $Method
        Uri        = [Uri]::new($BaseUrl, $Path)
        Headers    = $headers
        TimeoutSec = $TimeoutSec
    }
    if ($null -ne $Body) {
        $request['Body'] = $Body | ConvertTo-Json -Depth 10 -Compress
        $request['ContentType'] = 'application/json'
    }
    Invoke-RestMethod @request
}

function Measure-Call([scriptblock]$Call) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $value = & $Call
    $watch.Stop()
    return @{ Value = $value; Ms = [int]$watch.Elapsed.TotalMilliseconds }
}

function Save-Image([string]$Base64, [string]$Name) {
    if ([string]::IsNullOrEmpty($Base64)) {
        # KoboldCpp answers HTTP 200 with an empty image when generation fails internally.
        $perf = try { Invoke-Kobold GET 'api/extra/perf' } catch { $null }
        throw "KoboldCpp returned an empty image (total_img_gens=$($perf.total_img_gens)). Check the KoboldCpp console. Common causes: insufficient VRAM while a text model shares the GPU (try a smaller text model, --sdoffloadcpu, --sdvramlimit or a separate image instance) or missing multi-file components (--sdllm/--sdvae/--sdclip*)."
    }
    $bytes = [Convert]::FromBase64String($Base64)
    $isPng = $bytes.Length -gt 8 -and $bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50 -and $bytes[2] -eq 0x4E -and $bytes[3] -eq 0x47
    New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
    $path = Join-Path $outputDir $Name
    [IO.File]::WriteAllBytes($path, $bytes)
    return @{ Path = $path; Bytes = $bytes.Length; IsPng = $isPng }
}

# --- Read-only probes -------------------------------------------------------------------------------------
try {
    $version = Invoke-Kobold GET 'api/extra/version'
    Add-Result 'Version' 'PASS' ("{0} {1}; llm={2}; txt2img={3}; embeddings={4}; vision={5}; protected={6}" -f `
            $version.result, $version.version, $version.llm, $version.txt2img, $version.embeddings, $version.vision, $version.protected)
}
catch {
    Add-Result 'Version' 'FAIL' "Could not reach KoboldCpp at $BaseUrl : $($_.Exception.Message)"
    $results | Format-Table -AutoSize -Wrap
    exit 1
}

if ($version.llm) {
    try {
        $models = Invoke-Kobold GET 'v1/models'
        Add-Result 'Text model' 'PASS' (($models.data | ForEach-Object { $_.id }) -join ', ')
    }
    catch { Add-Result 'Text model' 'FAIL' $_.Exception.Message }
}
else {
    Add-Result 'Text model' 'WARN' 'KoboldCpp reports no text model (llm=false).'
}

if ($version.txt2img) {
    try {
        $sdModels = @(Invoke-Kobold GET 'sdapi/v1/sd-models')
        $names = $sdModels | ForEach-Object { if ($_.model_name) { $_.model_name } else { $_.title } }
        Add-Result 'Image model' 'PASS' ($names -join ', ')
    }
    catch { Add-Result 'Image model' 'WARN' "txt2img=true but /sdapi/v1/sd-models failed: $($_.Exception.Message)" }
}
else {
    Add-Result 'Image model' 'WARN' 'KoboldCpp reports no image model (txt2img=false).'
}

# --- Optional generation checks ---------------------------------------------------------------------------
if ($IncludeGeneration -and $version.llm) {
    $chatBody = @{
        messages    = @(@{ role = 'user'; content = 'Reply with exactly one word: ready' })
        max_tokens  = 16
        temperature = 0
    }

    try {
        $chat = Measure-Call { Invoke-Kobold POST 'v1/chat/completions' $chatBody }
        $text = $chat.Value.choices[0].message.content
        if ([string]::IsNullOrWhiteSpace($text)) { throw 'Empty completion.' }
        Add-Result 'Chat (non-streaming)' 'PASS' ("{0} ms; model={1}; reply='{2}'" -f $chat.Ms, $chat.Value.model, $text.Trim())
    }
    catch { Add-Result 'Chat (non-streaming)' 'FAIL' $_.Exception.Message }

    $client = [System.Net.Http.HttpClient]::new()
    try {
        $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSec)
        if ($ApiKey) { $client.DefaultRequestHeaders.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $ApiKey) }
        $chatBody['stream'] = $true
        $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, [Uri]::new($BaseUrl, 'v1/chat/completions'))
        $request.Content = [System.Net.Http.StringContent]::new(($chatBody | ConvertTo-Json -Depth 10 -Compress), [Text.Encoding]::UTF8, 'application/json')
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $response = $client.SendAsync($request, [System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
        [void]$response.EnsureSuccessStatusCode()
        $reader = [IO.StreamReader]::new($response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
        $chunks = 0; $firstChunkMs = $null; $done = $false; $streamed = ''; $reasoningChunks = 0; $finish = $null
        while (-not $reader.EndOfStream) {
            $line = $reader.ReadLine()
            if (-not $line.StartsWith('data:')) { continue }
            $payload = $line.Substring(5).Trim()
            if ($payload -eq '[DONE]') { $done = $true; break }
            $chunks++
            if ($null -eq $firstChunkMs) { $firstChunkMs = [int]$watch.Elapsed.TotalMilliseconds }
            $choice = ($payload | ConvertFrom-Json).choices[0]
            # Reasoning models stream hidden thinking separately from the visible reply.
            if ($choice.delta.reasoning_content) { $reasoningChunks++ }
            if ($choice.delta.content) { $streamed += $choice.delta.content }
            if ($choice.finish_reason) { $finish = $choice.finish_reason }
        }
        $watch.Stop()
        if ($chunks -eq 0) { throw 'No SSE data chunks received.' }
        Add-Result 'Chat (streaming)' 'PASS' ("{0} chunks ({1} reasoning); first chunk {2} ms; total {3} ms; finish={4}; [DONE]={5}; reply='{6}'" -f `
                $chunks, $reasoningChunks, $firstChunkMs, [int]$watch.Elapsed.TotalMilliseconds, $finish, $done, $streamed.Trim())
    }
    catch { Add-Result 'Chat (streaming)' 'FAIL' $_.Exception.Message }
    finally { $client.Dispose() }
}

if ($IncludeGeneration -and $version.txt2img) {
    $initImage = $null
    try {
        $txt = Measure-Call {
            Invoke-Kobold POST 'sdapi/v1/txt2img' @{
                prompt = 'a simple red circle centered on a plain white background'
                width = 256; height = 256; steps = 8; seed = 42; cfg_scale = 5
            }
        }
        $saved = Save-Image $txt.Value.images[0] 'txt2img.png'
        $initImage = $txt.Value.images[0]
        $status = if ($saved.IsPng) { 'PASS' } else { 'WARN' }
        Add-Result 'txt2img' $status ("{0} ms; {1} bytes; png={2}; saved {3}" -f $txt.Ms, $saved.Bytes, $saved.IsPng, $saved.Path)
    }
    catch { Add-Result 'txt2img' 'FAIL' $_.Exception.Message }

    if ($initImage) {
        # Reference-conditioned generation has two API paths. Some image models (e.g. instruction-edit models)
        # only work through one of them, so each is reported separately and at least one must succeed.
        $referencePaths = @{}

        try {
            $img = Measure-Call {
                Invoke-Kobold POST 'sdapi/v1/img2img' @{
                    init_images = @($initImage)
                    prompt = 'a simple blue circle centered on a plain white background'
                    denoising_strength = 0.6
                    width = 256; height = 256; steps = 8; seed = 42; cfg_scale = 5
                }
            }
            $saved = Save-Image $img.Value.images[0] 'img2img.png'
            $referencePaths['img2img'] = $saved.IsPng
            $status = if ($saved.IsPng) { 'PASS' } else { 'WARN' }
            Add-Result 'img2img (A1111)' $status ("{0} ms; {1} bytes; png={2}; saved {3}" -f $img.Ms, $saved.Bytes, $saved.IsPng, $saved.Path)
        }
        catch { Add-Result 'img2img (A1111)' 'WARN' $_.Exception.Message }

        $client = [System.Net.Http.HttpClient]::new()
        try {
            $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSec)
            if ($ApiKey) { $client.DefaultRequestHeaders.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $ApiKey) }
            $form = [System.Net.Http.MultipartFormDataContent]::new()
            $imagePart = [System.Net.Http.ByteArrayContent]::new([Convert]::FromBase64String($initImage))
            $imagePart.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new('image/png')
            $form.Add($imagePart, 'image', 'reference.png')
            $form.Add([System.Net.Http.StringContent]::new('make the circle blue, keep everything else the same'), 'prompt')
            $form.Add([System.Net.Http.StringContent]::new('256x256'), 'size')
            $form.Add([System.Net.Http.StringContent]::new('b64_json'), 'response_format')
            $watch = [Diagnostics.Stopwatch]::StartNew()
            $response = $client.PostAsync([Uri]::new($BaseUrl, 'v1/images/edits'), $form).GetAwaiter().GetResult()
            $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            $watch.Stop()
            [void]$response.EnsureSuccessStatusCode()
            $saved = Save-Image (($text | ConvertFrom-Json).data[0].b64_json) 'image-edit.png'
            $referencePaths['edits'] = $saved.IsPng
            $status = if ($saved.IsPng) { 'PASS' } else { 'WARN' }
            Add-Result 'Image edit (OpenAI)' $status ("{0} ms; {1} bytes; png={2}; saved {3}" -f `
                    [int]$watch.Elapsed.TotalMilliseconds, $saved.Bytes, $saved.IsPng, $saved.Path)
        }
        catch { Add-Result 'Image edit (OpenAI)' 'WARN' $_.Exception.Message }
        finally { $client.Dispose() }

        if ($referencePaths.Values -notcontains $true) {
            Add-Result 'Reference generation' 'FAIL' 'Neither /sdapi/v1/img2img nor /v1/images/edits produced an image.'
        }
        else {
            Add-Result 'Reference generation' 'PASS' ("Working path(s): {0}" -f (($referencePaths.GetEnumerator() | Where-Object Value | ForEach-Object Key) -join ', '))
        }
    }
    else {
        Add-Result 'Reference generation' 'SKIP' 'Needs a successful txt2img result as the reference image.'
    }
}

if (-not $IncludeGeneration) {
    Add-Result 'Generation checks' 'SKIP' 'Re-run with -IncludeGeneration to test chat streaming, txt2img, img2img and image edits.'
}

$results | Format-Table -AutoSize -Wrap
if ($results.Status -contains 'FAIL') { exit 1 }
