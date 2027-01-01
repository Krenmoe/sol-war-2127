namespace SolWar.Core;

public static class CodexText
{
    public static IReadOnlyList<(string Title, string Body)> Sections { get; } =
    [
        ("The War",
            "This is a fictional 2027 board game, not a forecast or a military manual. The Continental Axis is led by China, with Russia and Iran. The Maritime Alliance is led by the United States, with the United Kingdom, Japan, Australia, and South Korea. The rest of the board is split by geography and wartime alignment."),
        ("Commanders",
            "Two capital countries decide the war: the United States for the Maritime Alliance and China for the Continental Axis. A match may have two, three, or four commanders. With three or four, each alliance splits its remaining starting territories. Each commander has a private treasury, technology, and pieces. Allies win or lose together."),
        ("Tutorial, Solo, and Online",
            "Tutorial walks one allied turn. Solo play sets AI difficulty from 1 Recruit to 10 Impossible. Online play is host-authoritative over TCP port 21270."),
        ("Victory",
            "You win at the end of your Income phase if you hold the enemy capital, or if you hold at least 10 key territories. India starts neutral."),
        ("Turn Phases",
            "Each commander acts in four phases. Research/Build: spend credits on technology and queue pieces. Deploy and Move: place queued pieces on factories you control, then move. Combat: resolve every contested territory. Income: collect credits from territories you control."),
        ("Credits and Factories",
            "Territories pay 1 to 8 credits. Factories can deploy newly built pieces, up to the territory income each turn."),
        ("Domains",
            "Every piece belongs to one domain. Ground: infantry, armor, artillery, combat robots, and SAM batteries. Air: fighters, bombers, and drone swarms. Sea: destroyers, carriers, submarines, and battleships. Space: satellites, orbital weapons platforms, space fighters, and shuttles."),
        ("Movement",
            "Pieces spend 1 move to enter an adjacent space. Ground pieces move only on land. Sea pieces move only in sea zones. Air pieces can cross land and sea, limited by their move. Space pieces move only in the orbital band. SAM batteries never move. Aerial Refueling gives sea, air, and space pieces +1 move. Sea and space pieces are placed from a factory you control into an adjacent sea or orbit zone."),
        ("Combat",
            "Combat is fought in simultaneous rounds. Each firing piece rolls a d6 and hits if the roll is equal to or less than its attack or defense. Combat robots suppress enemy pieces before dice are rolled. SAM batteries cancel incoming hits. Space pieces in an orbital zone adjacent to the battle can strike or support without leaving orbit. The attacker may retreat after a round."),
        ("Units",
            string.Join("\n", Catalog.Units.Values.Select(u =>
                $"{u.Name}: cost {u.Cost}, attack {u.Attack}, defense {u.Defense}, move {u.Move}. {u.Codex}"))),
        ("Technology",
            string.Join("\n", Catalog.Techs.Values.Select(t => $"{t.Name} ({t.Cost}): {t.Codex}"))),
        ("The Board",
            "The board is an original printed world map: faction-colored territories, names and income on each space, numbered sea zones, capital stars, and an orbital band. Click a territory or sea zone to zoom in and see its pieces. Esc or World returns to the full board.")
    ];
}
