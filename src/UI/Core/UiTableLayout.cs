using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Column-aligned table: headers and cells share the same X/width so labels sit on the data.
/// </summary>
public readonly struct UiTableLayout {
    public UiTableLayout(int x, int headerY, int rowY, int rowHeight, params int[] columnWidths) {
        X = x;
        HeaderY = headerY;
        RowY = rowY;
        RowHeight = rowHeight;
        Columns = columnWidths;
        Xs = new int[columnWidths.Length];
        var cursor = x;
        for (var i = 0; i < columnWidths.Length; i++) {
            Xs[i] = cursor;
            cursor += columnWidths[i];
        }

        Width = cursor - x;
    }

    public int X { get; }
    public int HeaderY { get; }
    public int RowY { get; }
    public int RowHeight { get; }
    public int Width { get; }
    public int[] Columns { get; }
    public int[] Xs { get; }
    public int ColumnCount => Columns.Length;

    public Rectangle Header(int col, int height = 28) {
        return new Rectangle(Xs[col], HeaderY, Columns[col], height);
    }

    public Rectangle Cell(int row, int col, int padX = 4, int padY = 4) {
        return new Rectangle(
            Xs[col] + padX,
            RowY + row * RowHeight + padY,
            Math.Max(8, Columns[col] - padX * 2),
            Math.Max(8, RowHeight - padY * 2));
    }

    public Rectangle Row(int row) {
        return new Rectangle(X, RowY + row * RowHeight, Width, RowHeight);
    }
}
