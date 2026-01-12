package studio.desertcube.t1infra.admin;

import javafx.animation.KeyFrame;
import javafx.animation.Timeline;
import javafx.application.Platform;
import javafx.beans.property.SimpleStringProperty;
import javafx.collections.FXCollections;
import javafx.collections.ObservableList;
import javafx.geometry.Insets;
import javafx.scene.Scene;
import javafx.scene.control.Button;
import javafx.scene.control.CheckBox;
import javafx.scene.control.ComboBox;
import javafx.scene.control.Label;
import javafx.scene.control.Slider;
import javafx.scene.control.Tab;
import javafx.scene.control.TabPane;
import javafx.scene.control.TableColumn;
import javafx.scene.control.TableView;
import javafx.scene.control.TextArea;
import javafx.scene.control.TextField;
import javafx.scene.control.ToolBar;
import javafx.scene.layout.BorderPane;
import javafx.scene.layout.HBox;
import javafx.scene.layout.Priority;
import javafx.scene.layout.VBox;
import javafx.stage.Stage;
import javafx.util.Duration;
import org.springframework.stereotype.Component;
import studio.desertcube.t1infra.api.StudioApiController;
import studio.desertcube.t1infra.db.Store;
import studio.desertcube.t1infra.fault.FaultSettings;
import studio.desertcube.t1infra.log.RequestLog;
import studio.desertcube.t1infra.seed.SeedCatalog;

import java.util.List;
import java.util.Map;

@Component
public class AdminWindow {
    private final Store store;
    private final FaultSettings faults;
    private final RequestLog log;

    private final ObservableList<Map<String, Object>> steamRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> accountRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> lobbyRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> queueRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> matchRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> chatRows = FXCollections.observableArrayList();
    private final ObservableList<Map<String, Object>> mapRows = FXCollections.observableArrayList();
    private final ObservableList<RequestLog.Entry> httpRows = FXCollections.observableArrayList();
    private TextArea console;
    private Label status;

    public AdminWindow(Store store, FaultSettings faults, RequestLog log) {
        this.store = store;
        this.faults = faults;
        this.log = log;
    }

    public void show(Stage stage) {
        status = new Label();
        console = new TextArea();
        console.setEditable(false);
        console.setPrefRowCount(7);
        console.setStyle("-fx-font-family: Consolas, monospace; -fx-font-size: 12;");

        BorderPane root = new BorderPane();
        root.setTop(buildToolbar());
        root.setCenter(buildTabs());
        VBox bottom = new VBox(4, status, console);
        bottom.setPadding(new Insets(8));
        root.setBottom(bottom);

        Scene scene = new Scene(root, 1480, 920);
        scene.getStylesheets().add(getClass().getResource("/admin.css").toExternalForm());
        stage.setTitle("T1 Infrastructure  ·  studio mock  ·  :" + 5055);
        stage.setScene(scene);
        stage.show();

        Timeline tick = new Timeline(new KeyFrame(Duration.millis(750), e -> refresh()));
        tick.setCycleCount(Timeline.INDEFINITE);
        tick.play();
        refresh();
        log.console("Admin GUI ready. HTTP on 0.0.0.0:5055  version " + StudioApiController.VERSION);
    }

    private ToolBar buildToolbar() {
        Button reset = new Button("Reset DB");
        reset.setOnAction(e -> {
            store.resetAndReseed();
            refresh();
        });
        Button reseed = new Button("Reseed catalog");
        reseed.setOnAction(e -> {
            store.seedIfNeeded(false);
            refresh();
        });

        CheckBox steamOutage = new CheckBox("Steam outage");
        steamOutage.selectedProperty().addListener((o, a, b) -> faults.setSteamOutage(b));
        CheckBox timeout = new CheckBox("Force timeout (>3s)");
        timeout.selectedProperty().addListener((o, a, b) -> faults.setForceTimeout(b));

        Slider delay = new Slider(0, 2000, 0);
        delay.setPrefWidth(140);
        delay.setShowTickLabels(true);
        delay.setMajorTickUnit(1000);
        Label delayLabel = new Label("Delay 0ms");
        delay.valueProperty().addListener((o, a, b) -> {
            int ms = b.intValue();
            faults.setDelayMs(ms);
            delayLabel.setText("Delay " + ms + "ms");
        });

        Button fail = new Button("Fail next request");
        fail.setOnAction(e -> {
            faults.setFailNext(faults.getFailNext() + 1);
            log.console("Will fail next " + faults.getFailNext() + " HTTP call(s) with 503");
        });

        ComboBox<String> dummyPlaylist = new ComboBox<>(FXCollections.observableArrayList(
                "quick", "quick-1v1", "quick-2v2", "ranked"));
        dummyPlaylist.getSelectionModel().select("quick-1v1");
        Button queueDummy = new Button("Queue dummy opponent");
        queueDummy.setOnAction(e -> {
            var result = store.queueDummy(dummyPlaylist.getValue());
            log.console("Queue dummy: " + result);
            refresh();
        });

        Button online = new Button("All online");
        online.setOnAction(e -> store.setAllPresence(true));
        Button offline = new Button("All offline");
        offline.setOnAction(e -> store.setAllPresence(false));

        ComboBox<String> from = new ComboBox<>(FXCollections.observableArrayList(
                SeedCatalog.PERSONAS.stream().map(SeedCatalog.Persona::persona).toList()));
        from.getSelectionModel().selectFirst();
        TextField chat = new TextField();
        chat.setPromptText("Inject chat…");
        chat.setPrefWidth(180);
        Button send = new Button("Inject chat");
        send.setOnAction(e -> {
            store.injectChat(from.getValue(), chat.getText().isBlank() ? "Dummy ping from admin." : chat.getText(), "global");
            chat.clear();
            refresh();
        });

        return new ToolBar(
                reset, reseed,
                new Label(" | "),
                steamOutage, timeout, delayLabel, delay, fail,
                new Label(" | "),
                dummyPlaylist, queueDummy, online, offline,
                new Label(" | "),
                from, chat, send);
    }

    private TabPane buildTabs() {
        TabPane tabs = new TabPane();
        tabs.getTabs().add(tab("DevAccount", table(steamRows, "steamId", "persona", "nickname", "claimed", "deviceId")));
        tabs.getTabs().add(tab("Accounts", table(accountRows, "id", "device_id", "steam_id", "steam_persona", "nickname", "rank_level", "emblem")));
        tabs.getTabs().add(tab("Lobbies", table(lobbyRows, "lobbyId", "name", "mapId", "privacy", "status", "hostNickname", "maxPlayers")));
        tabs.getTabs().add(tab("Queue", table(queueRows, "account_id", "name", "playlist", "queued_at")));
        tabs.getTabs().add(tab("Matches", table(matchRows, "match_id", "playlist", "status", "host_id", "guest_id", "map_id")));
        tabs.getTabs().add(tab("Chat", table(chatRows, "id", "from_id", "to_id", "lobby_id", "channel", "text")));
        tabs.getTabs().add(tab("Maps", table(mapRows, "mapId", "displayName", "kind", "faction", "description")));

        TableView<RequestLog.Entry> http = new TableView<>(httpRows);
        http.getColumns().addAll(
                col("time", e -> e.atIso()),
                col("method", RequestLog.Entry::method),
                col("path", RequestLog.Entry::path),
                col("status", e -> String.valueOf(e.status())),
                col("ms", e -> String.valueOf(e.durationMs())),
                col("note", RequestLog.Entry::note)
        );
        http.setColumnResizePolicy(TableView.CONSTRAINED_RESIZE_POLICY_FLEX_LAST_COLUMN);
        VBox httpBox = new VBox(6);
        Button clear = new Button("Clear HTTP log");
        clear.setOnAction(e -> {
            log.clearHttp();
            refresh();
        });
        httpBox.setPadding(new Insets(8));
        VBox.setVgrow(http, Priority.ALWAYS);
        httpBox.getChildren().addAll(new HBox(clear), http);
        tabs.getTabs().add(tab("HTTP log", httpBox));

        TableView<Map<String, Object>> steamTable = table(steamRows, "steamId", "persona", "nickname", "claimed", "deviceId");
        Button drop = new Button("Drop selected session");
        drop.setOnAction(e -> {
            var row = steamTable.getSelectionModel().getSelectedItem();
            if (row != null) {
                store.dropSteamBySteamId(String.valueOf(row.get("steamId")));
                refresh();
            }
        });
        VBox steamBox = new VBox(6, new HBox(drop), steamTable);
        steamBox.setPadding(new Insets(8));
        VBox.setVgrow(steamTable, Priority.ALWAYS);
        tabs.getTabs().set(0, tab("DevAccount", steamBox));
        tabs.getTabs().forEach(t -> t.setClosable(false));
        return tabs;
    }

    private static Tab tab(String title, javafx.scene.Node content) {
        return new Tab(title, content);
    }

    @SafeVarargs
    private static TableView<Map<String, Object>> table(ObservableList<Map<String, Object>> rows, String... keys) {
        TableView<Map<String, Object>> tv = new TableView<>(rows);
        for (String key : keys) {
            TableColumn<Map<String, Object>, String> col = new TableColumn<>(key);
            col.setCellValueFactory(c -> new SimpleStringProperty(c.getValue() == null || c.getValue().get(key) == null
                    ? "" : String.valueOf(c.getValue().get(key))));
            tv.getColumns().add(col);
        }
        tv.setColumnResizePolicy(TableView.CONSTRAINED_RESIZE_POLICY_FLEX_LAST_COLUMN);
        return tv;
    }

    private static TableColumn<RequestLog.Entry, String> col(String title, java.util.function.Function<RequestLog.Entry, String> fn) {
        TableColumn<RequestLog.Entry, String> c = new TableColumn<>(title);
        c.setCellValueFactory(x -> new SimpleStringProperty(fn.apply(x.getValue())));
        return c;
    }

    private void refresh() {
        Platform.runLater(() -> {
            replace(steamRows, store.listPersonas());
            replace(accountRows, store.listAccounts());
            replace(lobbyRows, store.listLobbies(null));
            replace(queueRows, store.listQueue());
            replace(matchRows, store.listMatches());
            replace(chatRows, store.listChatRaw());
            replace(mapRows, store.listMaps());
            httpRows.setAll(log.snapshotHttp());
            List<String> lines = log.snapshotConsole();
            console.setText(String.join("\n", lines));
            console.setScrollTop(Double.MAX_VALUE);
            status.setText("HTTP  http://0.0.0.0:5055   accounts=" + store.accountCount()
                    + "   hash=" + store.expectedDataHash().substring(0, 12)
                    + "   steamOutage=" + faults.isSteamOutage()
                    + "   delay=" + faults.getDelayMs() + "ms"
                    + "   failNext=" + faults.getFailNext());
        });
    }

    private static void replace(ObservableList<Map<String, Object>> target, List<Map<String, Object>> src) {
        target.setAll(src);
    }
}
