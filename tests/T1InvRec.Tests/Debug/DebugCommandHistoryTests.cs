using T1InvRec.Data.Debug;
using T1InvRec.Data.Debug.Commands;

namespace T1InvRec.Tests.Debug;

public sealed class DebugCommandHistoryTests {
    [Fact]
    public void ConsecutiveDuplicate_DoesNotUseASlot() {
        var history = new DebugCommandHistory();
        history.Record("help");
        history.Record("help");
        history.Record("clear");
        Assert.Equal(new[] { "help", "clear" }, history.Lines);
        Assert.Equal(2, history.FamilyUses["help"]);
    }

    [Fact]
    public void VaryingParameters_ShareAFamily() {
        var history = new DebugCommandHistory();
        history.Record("spawn_infantry 1");
        history.Record("spawn_infantry 9");
        history.Record("fog true");
        Assert.Equal(2, history.FamilyUses["spawn_infantry"]);
        Assert.Equal(1, history.FamilyUses["fog"]);
    }

    [Fact]
    public void Alias_CountsTowardCanonicalFamily() {
        var registry = DebugCommandCatalog.CreateDefault();
        var history = new DebugCommandHistory(registry: registry);
        history.Record("show_collision_box true");
        history.Record("show_collition_box false");
        Assert.Equal(2, history.FamilyUses["collision_box"]);
        Assert.Equal(2, history.Lines.Count);
    }

    [Fact]
    public void OverCap_DropsRareCommandBeforeFrequentVariants() {
        var history = new DebugCommandHistory(maxEntries: 6);
        history.Record("credits");
        for (var i = 0; i < 6; i++) {
            history.Record("spawn_infantry " + i);
        }

        Assert.Equal(6, history.Lines.Count);
        Assert.DoesNotContain("credits", history.Lines);
        Assert.All(history.Lines, line => Assert.StartsWith("spawn_infantry ", line, StringComparison.Ordinal));
    }

    [Fact]
    public void OverCap_KeepsFrequentFamilyWhenAddingAnotherOneOff() {
        var history = new DebugCommandHistory(maxEntries: 4);
        history.Record("spawn_infantry 1");
        history.Record("spawn_infantry 2");
        history.Record("spawn_infantry 3");
        history.Record("spawn_infantry 4");
        history.Record("help");
        Assert.Equal(4, history.Lines.Count);
        Assert.DoesNotContain("help", history.Lines);
        Assert.Equal(4, history.Lines.Count(line => line.StartsWith("spawn_infantry ", StringComparison.Ordinal)));
    }

    [Fact]
    public void Store_RoundTripsLinesAndFamilyUses() {
        var temp = Path.Combine(Path.GetTempPath(), "t1-term-hist-" + Guid.NewGuid().ToString("N"));
        try {
            var store = DebugCommandHistoryStore.LoadOrCreate(temp);
            var history = new DebugCommandHistory();
            history.Record("fog true");
            history.Record("spawn_infantry 4");
            history.Record("spawn_infantry 8");
            store.CopyFrom(history);
            store.Save();

            var loaded = DebugCommandHistoryStore.LoadOrCreate(temp);
            var restored = new DebugCommandHistory();
            restored.Load(loaded.State.Lines, loaded.State.FamilyUses);
            Assert.Equal(history.Lines, restored.Lines);
            Assert.Equal(2, restored.FamilyUses["spawn_infantry"]);
            Assert.True(File.Exists(Path.Combine(temp, "config", "platform", "debug_terminal_history.json")));
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, true);
            }
        }
    }

    [Fact]
    public void Session_UpArrowWalksSavedLines_AndPersists() {
        var persisted = 0;
        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), new DebugRuntimeState()) {
            PersistHistory = () => persisted++
        };
        session.InsertText("help");
        session.Submit();
        session.InsertText("clear");
        session.Submit();
        Assert.Equal(2, persisted);
        session.HistoryPrevious();
        Assert.Equal("clear", session.InputLine);
        session.HistoryPrevious();
        Assert.Equal("help", session.InputLine);
        session.HistoryNext();
        Assert.Equal("clear", session.InputLine);
        session.HistoryNext();
        Assert.Equal("", session.InputLine);
    }
}
