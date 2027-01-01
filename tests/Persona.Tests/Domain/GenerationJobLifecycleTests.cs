using Persona.Domain.Jobs;

namespace Persona.Tests.Domain;

public sealed class GenerationJobLifecycleTests
{
    [Theory]
    [InlineData(GenerationJobStatus.Pending, GenerationJobStatus.Leased)]
    [InlineData(GenerationJobStatus.Pending, GenerationJobStatus.Cancelled)]
    [InlineData(GenerationJobStatus.Leased, GenerationJobStatus.Running)]
    [InlineData(GenerationJobStatus.Leased, GenerationJobStatus.Pending)]
    [InlineData(GenerationJobStatus.Leased, GenerationJobStatus.Cancelled)]
    [InlineData(GenerationJobStatus.Running, GenerationJobStatus.Succeeded)]
    [InlineData(GenerationJobStatus.Running, GenerationJobStatus.Failed)]
    [InlineData(GenerationJobStatus.Running, GenerationJobStatus.Cancelled)]
    [InlineData(GenerationJobStatus.Running, GenerationJobStatus.Pending)]
    public void Allowed_transitions_are_accepted(GenerationJobStatus from, GenerationJobStatus to)
    {
        Assert.True(GenerationJobLifecycle.CanTransition(from, to));
        GenerationJobLifecycle.EnsureCanTransition(from, to);
    }

    [Theory]
    [InlineData(GenerationJobStatus.Pending, GenerationJobStatus.Running)]
    [InlineData(GenerationJobStatus.Pending, GenerationJobStatus.Succeeded)]
    [InlineData(GenerationJobStatus.Pending, GenerationJobStatus.Failed)]
    [InlineData(GenerationJobStatus.Leased, GenerationJobStatus.Succeeded)]
    [InlineData(GenerationJobStatus.Running, GenerationJobStatus.Running)]
    public void Skipping_lifecycle_steps_is_rejected(GenerationJobStatus from, GenerationJobStatus to)
    {
        Assert.False(GenerationJobLifecycle.CanTransition(from, to));
        Assert.Throws<InvalidOperationException>(() => GenerationJobLifecycle.EnsureCanTransition(from, to));
    }

    [Theory]
    [InlineData(GenerationJobStatus.Succeeded)]
    [InlineData(GenerationJobStatus.Failed)]
    [InlineData(GenerationJobStatus.Cancelled)]
    public void Terminal_states_have_no_outgoing_transitions(GenerationJobStatus terminal)
    {
        Assert.True(GenerationJobLifecycle.IsTerminal(terminal));
        Assert.All(Enum.GetValues<GenerationJobStatus>(), target =>
            Assert.False(GenerationJobLifecycle.CanTransition(terminal, target)));
    }
}
