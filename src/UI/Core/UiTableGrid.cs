using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Preallocated RTS lobby / skirmish table: Player, Team, Position, Faction, Color.
///     Column geometry is computed into fixed arrays. Changing visible row count does not allocate.
/// </summary>
public sealed class UiTableGrid : UiElement {
    public static readonly string[] LobbyHeaders = ["Player", "Team", "Pos", "Faction", "Color"];

    private readonly int[] _columnWidths;
    private readonly int[] _columnX;
    private readonly Rectangle[] _headers;
    private readonly Rectangle[] _cells;
    private readonly Rectangle[] _rows;
    private readonly UiTextLabel[] _headerLabels;
    private int _visibleRows;

    public UiTableGrid(int x, int headerY, int rowY, int rowHeight, int maxRows, params int[] columnWidths) {
        if (columnWidths.Length == 0) {
            throw new ArgumentException("Table needs at least one column.", nameof(columnWidths));
        }

        MaxRows = Math.Max(1, maxRows);
        ColumnCount = columnWidths.Length;
        _columnWidths = columnWidths;
        _columnX = new int[ColumnCount];
        _headers = new Rectangle[ColumnCount];
        _cells = new Rectangle[MaxRows * ColumnCount];
        _rows = new Rectangle[MaxRows];
        _headerLabels = new UiTextLabel[ColumnCount];

        LocalBounds = new Rectangle(x, headerY, 0, 0);
        HeaderY = headerY;
        RowY = rowY;
        RowHeight = rowHeight;

        EnsureChildCapacity(ColumnCount);
        for (var col = 0; col < ColumnCount; col++) {
            _headerLabels[col] = new UiTextLabel {
                Color = UiTheme.TextAmber,
                Scale = UiType.Caption,
                CenterInBounds = true,
                Text = col < LobbyHeaders.Length ? LobbyHeaders[col] : string.Empty
            };
            AddChild(_headerLabels[col]);
        }

        Relayout();
        _visibleRows = MaxRows;
    }

    public int X => LocalBounds.X;
    public int HeaderY { get; }
    public int RowY { get; }
    public int RowHeight { get; }
    public int Width { get; private set; }
    public int ColumnCount { get; }
    public int MaxRows { get; }
    public int VisibleRows => _visibleRows;

    public void SetHeader(int column, string text) {
        _headerLabels[column].Text = text;
    }

    public void SetVisibleRows(int count) {
        var next = Math.Clamp(count, 0, MaxRows);
        if (next == _visibleRows) {
            return;
        }

        _visibleRows = next;
    }

    public Rectangle Header(int col, int height = 28) {
        return _headers[col] with { Height = height };
    }

    public Rectangle Cell(int row, int col, int padX = 4, int padY = 4) {
        _ = padX;
        _ = padY;
        return _cells[row * ColumnCount + col];
    }

    public Rectangle Row(int row) {
        return _rows[row];
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
    }

    public override void Draw(UiContext context) {
        for (var col = 0; col < ColumnCount; col++) {
            _headerLabels[col].LocalBounds = _headers[col];
        }
    }

    private void Relayout() {
        var x = LocalBounds.X;
        var cursor = x;
        for (var col = 0; col < ColumnCount; col++) {
            _columnX[col] = cursor;
            _headers[col] = new Rectangle(cursor, HeaderY, _columnWidths[col], 28);
            cursor += _columnWidths[col];
        }

        Width = cursor - x;
        LocalBounds = new Rectangle(x, HeaderY, Width, RowY - HeaderY + MaxRows * RowHeight);

        for (var row = 0; row < MaxRows; row++) {
            _rows[row] = new Rectangle(x, RowY + row * RowHeight, Width, RowHeight);
            for (var col = 0; col < ColumnCount; col++) {
                _cells[row * ColumnCount + col] = new Rectangle(
                    _columnX[col] + 4,
                    RowY + row * RowHeight + 4,
                    Math.Max(8, _columnWidths[col] - 8),
                    Math.Max(8, RowHeight - 8));
            }
        }
    }
}
