// SPDX-License-Identifier: Apache-2.0
using System;
using UnityEditor;
using UnityEngine;
using Site = Passage.Site;
using Status = Passage.Status;

public static class CheckVoyage
{
    static void Expect(bool condition, string message)
    {
        if (!condition) throw new Exception("Voyage check failed: " + message);
    }

    [MenuItem("Voyage/Run checks")]
    public static void Run()
    {
        var state = new Passage();
        Expect(!state.Place(7, Site.Garden) && !state.Place(-1, Site.Garden), "invalid plot");
        Expect(!state.Place(2, Site.Beacon) && state.timber == 6, "invalid cost");
        Expect(state.Place(4, Site.Grove), "valid plot");
        Expect(!state.NextTo(5, Site.Grove), "no adjacency across row ends");
        Expect(!state.Place(1, Site.Garden), "one placement per day");
        var copy = state.Copy();
        copy.cells[4] = Site.Garden;
        Expect(state.cells[4] == Site.Grove, "undo snapshot is independent");
        state.Sail();
        Expect(state.timber == 7 && state.food == 4, "settlement");
        Expect(!state.Place(4, Site.Shrine), "occupied plot");
        state.food = 0;
        state.Place(1, Site.Grove);
        state.Sail();
        Expect(state.Result == Status.Hungry, "starvation");
        var probe = new Passage();
        probe.Place(5, Site.Garden);
        probe.Sail();
        probe.Place(6, Site.Grove);
        probe.Sail();
        var preview = probe.Copy();
        preview.Place(0, Site.Shrine);
        preview.Sail();
        Expect(preview.light == 6 && probe.light == 0 && probe.cells[0] == Site.Empty, "wind and placement preview");
        Expect(!new Passage(3).Valid(), "unknown route");
        Expect(!new Passage { cells = new Site[2] }.Valid(), "truncated save");
        var drift = new Passage();
        while (drift.Result == Status.Sailing) drift.Sail();
        Expect(drift.Result == Status.Adrift, "missed target");
        drift.Sail();
        Expect(drift.turn == drift.Days, "terminal state");

        for (int route = 0; route < 3; route++)
        {
            var game = new Passage(route);
            int[] plots = { 5, 6, 0, 10, 1, 3, 9, 13, 11 };
            while (game.Result == Status.Sailing)
            {
                int day = game.turn;
                Expect(JsonUtility.FromJson<Passage>(JsonUtility.ToJson(game)).Valid(), "save round trip");
                if (day < plots.Length)
                {
                    var site = day == 0 ? Site.Garden : day == 1 ? Site.Grove :
                        day < 5 ? Site.Shrine : Site.Beacon;
                    Expect(game.Place(plots[day], site), $"route {route}, day {day}");
                }
                var expected = game.Yield();
                int grain = game.food;
                game.Sail();
                Expect(game.food == grain + expected.grain, "forecast matches harvest");
            }
            Expect(game.Result == Status.Arrived, "route " + route + " is winnable");
        }
        Debug.Log("Voyage checks passed: placement, economy, saves, endings, all three routes.");
    }
}
