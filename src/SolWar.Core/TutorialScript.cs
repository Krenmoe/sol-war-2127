namespace SolWar.Core;

public sealed class TutorialStep
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Prompt { get; init; }
}

public static class TutorialScript
{
    public static readonly TutorialStep[] Steps =
    [
        new()
        {
            Id = "welcome",
            Title = "Welcome, Commander",
            Prompt = "This tutorial walks one Concord turn. Click Continue, then follow the gold prompt."
        },
        new()
        {
            Id = "select_earth",
            Title = "Read the map",
            Prompt = "Click Helios Spire on Earth. The right panel shows income, owner, and the garrison."
        },
        new()
        {
            Id = "queue_legion",
            Title = "Research and Build",
            Prompt = "In the build bar, click Legion to queue one Iron Legion. Credits pay for the unit now."
        },
        new()
        {
            Id = "end_build",
            Title = "Leave the yards",
            Prompt = "Click End Phase to enter Deploy and Move."
        },
        new()
        {
            Id = "deploy",
            Title = "Deploy",
            Prompt = "Earth is selected. Press 2 to deploy the queued Iron Legion onto that factory."
        },
        new()
        {
            Id = "move",
            Title = "Move",
            Prompt = "Click Phobos Dock, then drag toward Ceres Exchange. Ships can take empty Belt worlds."
        },
        new()
        {
            Id = "end_move",
            Title = "Commit the move",
            Prompt = "Click End Phase. Unfought occupations resolve when Combat begins."
        },
        new()
        {
            Id = "combat",
            Title = "Combat",
            Prompt = "If a battle opens, use Resolve Round or Skip Battle. Then End Phase to collect income."
        },
        new()
        {
            Id = "income",
            Title = "Income",
            Prompt = "Click End Phase to collect income from worlds you control. That finishes the tutorial turn."
        },
        new()
        {
            Id = "done",
            Title = "Tutorial complete",
            Prompt = "You know the four phases. Start a real campaign from the menu when you are ready."
        }
    ];

    public static TutorialStep Current(GameState state) =>
        Steps[Math.Clamp(state.TutorialStep, 0, Steps.Length - 1)];

    public static void Notify(GameState state, string eventId)
    {
        if (state.Mode != GameMode.Tutorial || state.TutorialComplete)
        {
            return;
        }

        var step = Current(state);
        var advance = step.Id switch
        {
            "welcome" => eventId == "continue",
            "select_earth" => eventId == "select_earth",
            "queue_legion" => eventId == "queue_legion",
            "end_build" => eventId == "phase_deploy",
            "deploy" => eventId == "deploy_legion",
            "move" => eventId == "move_ceres",
            "end_move" => eventId is "phase_combat" or "phase_income",
            "combat" => eventId is "phase_income" or "battle_done",
            "income" => eventId == "turn_done",
            _ => false
        };

        if (!advance)
        {
            return;
        }

        state.TutorialStep = Math.Min(state.TutorialStep + 1, Steps.Length - 1);
        if (state.TutorialStep >= Steps.Length - 1)
        {
            state.TutorialComplete = true;
        }

        state.StatusMessage = Current(state).Prompt;
    }
}
