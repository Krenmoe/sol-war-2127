namespace SolWar.Core;

public static class CodexText
{
    public static IReadOnlyList<(string Title, string Body)> Sections { get; } =
    [
        ("The War",
            "The year is 2127. The Terran Concord holds the inner system from Mercury to Mars. The Outer Reach Combine holds Saturn, Titan, and the dark beyond. Between them lies a belt of freeports, ice vaults, and transfer lanes. This is a war of yards, income, and fleets."),
        ("Commanders",
            "Two main worlds decide the war: Helios Spire on Earth and Kronos Anchorage on Titan. A match may have two, three, or four commanders. With three or four, each alliance splits its remaining starting worlds among its commanders. Each commander has a private treasury, technology, and units. Allies share a faction and win or lose together."),
        ("Tutorial and Online",
            "Tutorial walks one Concord turn. Online play is host-authoritative over TCP port 21270. The host starts a 2, 3, or 4 commander lobby. Other players join with the host IP on a LAN or a forwarded port."),
        ("Victory",
            "You win at the end of your Income phase if you hold the enemy capital (Helios Spire on Earth for the Concord, Kronos Anchorage on Titan for the Combine), or if you hold at least 6 of the 9 key worlds: Earth, Luna, Mars, Ceres, Europa, Ganymede, Titan, Triton, and Charon."),
        ("Turn Phases",
            "Each power acts in four phases. Research/Build: spend credits on one-time technologies and queue units. Deploy & Move: place queued units on factories you owned at the start of the turn, then move units along the adjacency graph. Combat: resolve every contested region. Income: collect credits equal to the income of regions you own, then check victory."),
        ("Credits and Factories",
            "Regions pay 1 to 8 credits. Factories (income worlds marked as yards) can deploy newly built units. A factory may deploy a number of units each turn up to its income value. Capitals and major yards are factories."),
        ("Movement",
            "Units spend 1 move to enter an adjacent region. They may continue while move remains if they stay in friendly or empty space. Entering a region with enemy units ends that unit's move and contests the region. Ground units cannot enter stations or lanes. Orbital platforms never move. Fusion Torches give space units +1 move."),
        ("Combat",
            "Combat is fought in simultaneous rounds. Each firing unit rolls a d6 and hits if the roll is equal to or less than its attack (attacker) or defense (defender). Cipher Lances disable AI units before dice are rolled. Aegis Lattices cancel incoming hits. Hits are assigned by the owning player, cheapest units first if you skip. The attacker may retreat after a round to a friendly adjacent region. An undefended region changes hands without dice."),
        ("Units",
            string.Join("\n", Catalog.Units.Values.Select(u =>
                $"{u.Name}: cost {u.Cost}, attack {u.Attack}, defense {u.Defense}, move {u.Move}. {u.Codex}"))),
        ("Technology",
            string.Join("\n", Catalog.Techs.Values.Select(t => $"{t.Name} ({t.Cost}): {t.Codex}"))),
        ("The Map",
            "Twenty-seven regions form an orbital graph: worlds, Lagrange and moon stations, and two transfer lanes. Lines on the star map are legal fleet lanes. Region panels show income, owner, factory status, and the garrison.")
    ];
}
