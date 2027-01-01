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
            Prompt = "This tutorial walks one Maritime Alliance turn. The United States is the main allied power. Click Continue."
        },
        new()
        {
            Id = "select_capital",
            Title = "Read the board",
            Prompt = "Click Washington. The right panel shows income, owner, commander, and every piece in the territory."
        },
        new()
        {
            Id = "queue_armor",
            Title = "Research and Build",
            Prompt = "In the build bar, click Arm to queue one Armor counter. Credits pay for the piece now."
        },
        new()
        {
            Id = "end_build",
            Title = "Leave the factories",
            Prompt = "Click End Phase to enter Deploy and Move."
        },
        new()
        {
            Id = "deploy",
            Title = "Deploy",
            Prompt = "Washington is selected. Press 2 to deploy the queued Armor onto that factory."
        },
        new()
        {
            Id = "move",
            Title = "Move",
            Prompt = "Click Taiwan, then drag toward Southeast Asia. Empty neutral land can be taken."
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
            Prompt = "Click End Phase to collect income from territories you control. That finishes the tutorial turn."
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
            "select_capital" => eventId == "select_capital",
            "queue_armor" => eventId == "queue_armor",
            "end_build" => eventId == "phase_deploy",
            "deploy" => eventId == "deploy_armor",
            "move" => eventId == "move_sea",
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
