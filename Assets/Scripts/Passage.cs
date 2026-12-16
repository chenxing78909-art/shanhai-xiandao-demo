// SPDX-License-Identifier: Apache-2.0
using System;

// All rules live here. No scene, frame clock, random state or file I/O required.
[Serializable]
public sealed class Passage
{
    public const int Width = 5, Height = 3, Center = 7;
    public enum Site { Empty, Grove, Garden, Shrine, Beacon, Hall }
    public enum Tide { Calm, Rain, Wind, Storm }
    public enum Status { Sailing, Arrived, Hungry, Adrift }

    public static readonly int[] Cost = { 0, 2, 2, 3, 5 };
    public static readonly string[] Routes = { "青屿湾", "栖霞渡", "星沉海" };
    // One character per turn. Every route is deterministic and completely forecastable.
    static readonly string[] Forecasts = { "01230123", "023103213", "0312323032" };
    public int route, turn, timber = 6, food = 6, light;
    public bool built;
    public Site[] cells = new Site[Width * Height];
    public Passage(int route = 0)
    {
        this.route = route;
        cells[Center] = Site.Hall;
    }

    public int Days => Forecasts[route].Length;
    public int LightGoal => 10 + route * (7 + route);
    public int BeaconGoal => 2 + route;
    public int Beacons => Array.FindAll(cells, s => s == Site.Beacon).Length;
    public Tide Weather(int day) => (Tide)(Forecasts[route][day] - '0');
    public Status Result => food < 0 ? Status.Hungry :
        turn < Days ? Status.Sailing :
        Beacons >= BeaconGoal && light >= LightGoal ? Status.Arrived : Status.Adrift;

    public bool Valid()
    {
        if (route < 0 || route >= Routes.Length || turn < 0 || turn >= Days ||
            cells == null || cells.Length != Width * Height || cells[Center] != Site.Hall ||
            timber < 0 || food < 0 || light < 0 || timber > 999 || food > 999 || light > 999)
            return false;
        int count = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            if (i == Center) continue;
            if (cells[i] < Site.Empty || cells[i] > Site.Beacon) return false;
            if (cells[i] != Site.Empty) count++;
        }
        return !built && count <= turn;
    }

    public bool NextTo(int a, Site site)
    {
        int x = a % Width;
        return (x > 0 && cells[a-1] == site) || (x < Width-1 && cells[a+1] == site) ||
               (a >= Width && cells[a-Width] == site) ||
               (a < cells.Length-Width && cells[a+Width] == site);
    }

    public bool Affordable(Site site) => site > Site.Empty && site < Site.Hall &&
        timber >= Cost[(int)site] && (site != Site.Beacon || light >= 6);

    public bool Place(int index, Site site)
    {
        if (built || Result != Status.Sailing || index < 0 || index >= cells.Length ||
            cells[index] != Site.Empty || !Affordable(site)) return false;
        cells[index] = site;
        built = true;
        timber -= Cost[(int)site];
        if (site == Site.Beacon) light -= 6;
        return true;
    }

    // Includes tonight's weather, consumption and optional foraging. Shared with the HUD.
    public (int wood, int grain, int glow) Yield()
    {
        Tide tide = Weather(turn);
        int wood = 1 + (!built ? 3 : 0);
        int grain = (!built ? 3 : 0) - (route == 2 ? 3 : 2);
        int glow = 0;
        if (tide == Tide.Storm) grain -= Math.Max(0, 3 - Beacons);
        for (int i = 0; i < cells.Length; i++)
        {
            switch (cells[i])
            {
                case Site.Grove:
                    wood += 2 + (NextTo(i, Site.Hall) ? 1 : 0);
                    break;
                case Site.Garden:
                    grain += 2 + (NextTo(i, Site.Grove) ? 1 : 0) + (tide == Tide.Rain ? 2 : 0);
                    break;
                case Site.Shrine:
                    glow += 2 + (NextTo(i, Site.Garden) ? 2 : 0) + (tide == Tide.Wind ? 2 : 0);
                    break;
            }
        }
        return (wood, grain, glow);
    }

    public void Sail()
    {
        if (Result != Status.Sailing) return;
        var income = Yield();
        built = false;
        timber += income.wood;
        food += income.grain;
        light += income.glow;
        turn++;
    }

    public Passage Copy()
    {
        var next = (Passage)MemberwiseClone();
        next.cells = (Site[])cells.Clone();
        return next;
    }
}
