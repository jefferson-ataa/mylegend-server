using System.Runtime.InteropServices;
using Game.Sniffer.Core.Capture;
using Game.Sniffer.Core.Protocol;
using Serilog;

namespace Game.Sniffer.Viewer;

public sealed class MainForm : Form
{
    private const string AllSessions = "Todas as sessões";
    private const string AllDirections = "Todas";
    private const string ClientToServerLabel = "C->S";
    private const string ServerToClientLabel = "S->C";

    private static readonly Color SurfaceColor = Color.FromArgb(243, 244, 246);
    private static readonly Color BorderColor = Color.FromArgb(214, 217, 222);
    private static readonly Color HeaderBackColor = Color.FromArgb(55, 65, 81);
    private static readonly Color AlternateRowColor = Color.FromArgb(247, 248, 250);
    private static readonly Color SelectionColor = Color.FromArgb(37, 99, 235);
    private static readonly Color ClientToServerColor = Color.FromArgb(175, 82, 6);
    private static readonly Color ServerToClientColor = Color.FromArgb(21, 101, 192);
    private static readonly Color MismatchColor = Color.FromArgb(185, 28, 28);
    private static readonly Color FieldNameColor = Color.FromArgb(31, 41, 55);
    private static readonly Color FieldTypeColor = Color.FromArgb(120, 128, 140);
    private static readonly Color FieldValueColor = Color.FromArgb(21, 101, 192);

    private readonly Font _uiFont = SystemFonts.MessageBoxFont ?? new Font("Segoe UI", 9f);
    private readonly Font _monoFont = new("Consolas", 9f);
    private readonly Font _nodeNameFont;
    private readonly Font _nodeTypeFont;
    private readonly Font _boldCellFont;

    private readonly ToolStripButton _openButton = new("Abrir .pcap...") { DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ToolStripStatusLabel _statusLabel = new("Nenhum arquivo aberto.");
    private readonly ToolStripTextBox _opcodeFilterBox = new() { AutoSize = false, Size = new Size(150, 23) };
    private readonly ToolStripComboBox _directionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Size = new Size(90, 23) };
    private readonly ToolStripComboBox _sessionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Size = new Size(190, 23) };
    private readonly ToolStripButton _checksumOnlyCheckBox = new("Só checksum inválido") { DisplayStyle = ToolStripItemDisplayStyle.Text, CheckOnClick = true };
    private readonly ToolStripButton _unmappedOnlyCheckBox = new("Só sem mensagem") { DisplayStyle = ToolStripItemDisplayStyle.Text, CheckOnClick = true };
    private readonly ToolStripButton _copyOpcodesButton = new("Copiar opcodes sem mensagem") { DisplayStyle = ToolStripItemDisplayStyle.Text };

    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        VirtualMode = true,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoGenerateColumns = false,
        RowHeadersVisible = false,
        BorderStyle = BorderStyle.None,
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
        EnableHeadersVisualStyles = false,
        BackgroundColor = Color.White,
        ColumnHeadersHeight = 30,
    };

    // Header line + hex dump for the selected packet - not hierarchical data, so plain text is
    // the right fit; the decoded body itself is the tree beside it.
    private readonly TextBox _summaryBox = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        BorderStyle = BorderStyle.None,
        BackColor = Color.White,
    };

    private readonly TreeView _detailTree = new()
    {
        Dock = DockStyle.Fill,
        HideSelection = false,
        DrawMode = TreeViewDrawMode.OwnerDrawText,
        BorderStyle = BorderStyle.None,
        BackColor = Color.White,
        ShowLines = false,
        ShowPlusMinus = true,
        ShowRootLines = true,
        Indent = 18,
        ItemHeight = 20,
    };

    private readonly Dictionary<int, string> _formattedBodyCache = new();

    private SplitContainer _mainSplit = null!;
    private SplitContainer _detailSplit = null!;

    private IReadOnlyList<ObservedPacket> _all = [];
    private List<int> _filteredIndices = [];

    public MainForm()
    {
        Text = "Game.Sniffer.Viewer";
        Width = 1280;
        Height = 820;
        MinimumSize = new Size(900, 560);
        BackColor = SurfaceColor;
        Font = _uiFont;

        _nodeNameFont = new Font(_monoFont, FontStyle.Bold);
        _nodeTypeFont = new Font(_monoFont, FontStyle.Italic);
        _boldCellFont = new Font(_uiFont, FontStyle.Bold);
        _summaryBox.Font = _monoFont;
        _detailTree.Font = _monoFont;

        BuildLayout();
        WireEvents();
        PopulateStaticFilterOptions();
    }

    private void BuildLayout()
    {
        var toolbar = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Hidden,
            RenderMode = ToolStripRenderMode.System,
            Padding = new Padding(6, 4, 6, 4),
            ImageScalingSize = new Size(16, 16),
        };

        toolbar.Items.AddRange(
        [
            _openButton,
            new ToolStripSeparator(),
            new ToolStripLabel("Opcode:"),
            _opcodeFilterBox,
            new ToolStripLabel("Direção:"),
            _directionFilter,
            new ToolStripLabel("Sessão:"),
            _sessionFilter,
            new ToolStripSeparator(),
            _checksumOnlyCheckBox,
            _unmappedOnlyCheckBox,
            new ToolStripSeparator(),
            _copyOpcodesButton,
        ]);

        var statusBar = new StatusStrip { Dock = DockStyle.Bottom, SizingGrip = true };
        statusBar.Items.Add(_statusLabel);

        // Tree on the left, raw bytes on the right: the decoded fields are what gets read first and
        // they are the tall content, so they get the full height instead of a strip under the hex.
        _detailSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BackColor = BorderColor,
            SplitterWidth = 6,
        };

        _detailSplit.Panel1.Controls.Add(WrapInCard(_detailTree, "Mensagem decodificada"));
        _detailSplit.Panel2.Controls.Add(WrapInCard(_summaryBox, "Cabeçalho e bytes"));

        _mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            BackColor = BorderColor,
            SplitterWidth = 6,
        };

        _mainSplit.Panel1.Controls.Add(WrapInCard(_grid, null));
        _mainSplit.Panel2.Controls.Add(_detailSplit);

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = SurfaceColor };
        content.Controls.Add(_mainSplit);

        Controls.Add(content);
        Controls.Add(statusBar);
        Controls.Add(toolbar);

        AddColumn("Index", "#", 54, DataGridViewContentAlignment.MiddleRight);
        AddColumn("Time", "Hora", 104, DataGridViewContentAlignment.MiddleLeft, mono: true);
        AddColumn("Session", "Sessão", 150);
        AddColumn("Direction", "Dir", 54, DataGridViewContentAlignment.MiddleCenter);
        AddColumn("Code", "Código", 68, DataGridViewContentAlignment.MiddleRight, mono: true);
        AddColumn("Name", "Nome", 190);
        AddColumn("Length", "Tamanho", 72, DataGridViewContentAlignment.MiddleRight);
        AddColumn("Checksum", "Checksum", 84, DataGridViewContentAlignment.MiddleCenter);

        var preview = new DataGridViewTextBoxColumn
        {
            Name = "Preview",
            HeaderText = "Prévia",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 200,
        };

        preview.DefaultCellStyle.Font = _monoFont;
        _grid.Columns.Add(preview);

        StyleGrid();
    }

    // Every pane is a white surface with a thin border and its own caption; without this the
    // splitters read as arbitrary lines across one flat gray form.
    private Control WrapInCard(Control content, string? caption)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(1),
        };

        var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(4) };
        body.Controls.Add(content);
        card.Controls.Add(body);

        if (caption is not null)
        {
            var header = new Label
            {
                Dock = DockStyle.Top,
                Text = caption,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = SurfaceColor,
                ForeColor = FieldNameColor,
                Font = _boldCellFont,
            };

            card.Controls.Add(header);
        }

        return card;
    }

    private void AddColumn(
        string name,
        string header,
        int width,
        DataGridViewContentAlignment alignment = DataGridViewContentAlignment.MiddleLeft,
        bool mono = false)
    {
        var column = new DataGridViewTextBoxColumn { Name = name, HeaderText = header, Width = width };

        column.DefaultCellStyle.Alignment = alignment;

        if (mono)
        {
            column.DefaultCellStyle.Font = _monoFont;
        }

        _grid.Columns.Add(column);
    }

    private void StyleGrid()
    {
        _grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBackColor;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderBackColor;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = _boldCellFont;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

        _grid.DefaultCellStyle.Font = _uiFont;
        _grid.DefaultCellStyle.SelectionBackColor = SelectionColor;
        _grid.DefaultCellStyle.SelectionForeColor = Color.White;
        _grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

        _grid.AlternatingRowsDefaultCellStyle.BackColor = AlternateRowColor;
        _grid.GridColor = Color.FromArgb(233, 235, 238);
        _grid.RowTemplate.Height = 24;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // Both the minimum sizes and the distances have to wait until the panes are actually sized:
        // assigned during construction they are validated against the control's default 150x100 and
        // throw ("SplitterDistance deve ficar entre Panel1MinSize e Width - Panel2MinSize").
        _mainSplit.Panel1MinSize = 160;
        _mainSplit.Panel2MinSize = 160;
        _mainSplit.SplitterDistance = (int)(_mainSplit.Height * 0.55);

        _detailSplit.Panel1MinSize = 220;
        _detailSplit.Panel2MinSize = 200;
        _detailSplit.SplitterDistance = (int)(_detailSplit.Width * 0.55);
    }

    private void WireEvents()
    {
        _openButton.Click += OnOpenButtonClick;
        _grid.CellValueNeeded += OnCellValueNeeded;
        _grid.CellFormatting += OnCellFormatting;
        _grid.SelectionChanged += OnSelectionChanged;
        _detailTree.DrawNode += OnDrawTreeNode;
        _opcodeFilterBox.TextChanged += (_, _) => ApplyFilters();
        _directionFilter.SelectedIndexChanged += (_, _) => ApplyFilters();
        _sessionFilter.SelectedIndexChanged += (_, _) => ApplyFilters();
        _checksumOnlyCheckBox.CheckedChanged += (_, _) => ApplyFilters();
        _unmappedOnlyCheckBox.CheckedChanged += (_, _) => ApplyFilters();
        _copyOpcodesButton.Click += OnCopyOpcodesClick;
    }

    private void PopulateStaticFilterOptions()
    {
        _directionFilter.Items.AddRange([AllDirections, ClientToServerLabel, ServerToClientLabel]);
        _directionFilter.SelectedIndex = 0;

        _sessionFilter.Items.Add(AllSessions);
        _sessionFilter.SelectedIndex = 0;
    }

    private async void OnOpenButtonClick(object? sender, EventArgs e)
    {
        using var fileDialog = new OpenFileDialog
        {
            Filter = "Capturas (*.pcap;*.pcapng)|*.pcap;*.pcapng|Todos os arquivos (*.*)|*.*",
        };

        if (fileDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var endpointDialog = new ServerEndpointDialog();

        if (endpointDialog.ShowDialog(this) != DialogResult.OK || endpointDialog.Result is not { } server)
        {
            return;
        }

        _openButton.Enabled = false;
        _statusLabel.Text = "Carregando...";

        var progress = new Progress<int>(count => _statusLabel.Text = $"Carregando... {count} pacotes");
        var logger = new LoggerConfiguration().CreateLogger();

        try
        {
            var observed = await Task.Run(() => PcapFileReplayer.Replay(fileDialog.FileName, server, logger, progress));

            _all = observed;
            _formattedBodyCache.Clear();
            PopulateSessionFilterOptions();
            ApplyFilters();

            _statusLabel.Text = $"{_all.Count} pacotes carregados de {Path.GetFileName(fileDialog.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Falha ao abrir o arquivo:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Falha ao carregar o arquivo.";
        }
        finally
        {
            _openButton.Enabled = true;
        }
    }

    private void PopulateSessionFilterOptions()
    {
        var selected = _sessionFilter.SelectedItem as string ?? AllSessions;

        _sessionFilter.Items.Clear();
        _sessionFilter.Items.Add(AllSessions);

        foreach (var session in _all.Select(p => p.SessionLabel).Distinct().OrderBy(s => s, StringComparer.Ordinal))
        {
            _sessionFilter.Items.Add(session);
        }

        _sessionFilter.SelectedItem = _sessionFilter.Items.Contains(selected) ? selected : AllSessions;
    }

    private void ApplyFilters()
    {
        var opcodeQuery = _opcodeFilterBox.Text.Trim();
        var direction = _directionFilter.SelectedItem as string ?? AllDirections;
        var session = _sessionFilter.SelectedItem as string ?? AllSessions;
        var checksumOnly = _checksumOnlyCheckBox.Checked;
        var unmappedOnly = _unmappedOnlyCheckBox.Checked;

        var indices = new List<int>(_all.Count);

        for (var i = 0; i < _all.Count; i++)
        {
            var packet = _all[i];

            if (checksumOnly && packet.ChecksumOk)
            {
                continue;
            }

            if (unmappedOnly && HasMappedMessage(packet.Code))
            {
                continue;
            }

            if (direction == ClientToServerLabel && packet.Direction != PacketDirection.ClientToServer)
            {
                continue;
            }

            if (direction == ServerToClientLabel && packet.Direction != PacketDirection.ServerToClient)
            {
                continue;
            }

            if (session != AllSessions && packet.SessionLabel != session)
            {
                continue;
            }

            if (opcodeQuery.Length > 0 &&
                !packet.Code.ToString().Contains(opcodeQuery, StringComparison.OrdinalIgnoreCase) &&
                !packet.OpcodeName.Contains(opcodeQuery, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            indices.Add(i);
        }

        _filteredIndices = indices;

        // Reset to 0 first: shrinking RowCount directly while CellValueNeeded handlers still
        // reference the old (larger) _filteredIndices would ask for out-of-range rows mid-resize.
        _grid.RowCount = 0;
        _grid.RowCount = _filteredIndices.Count;
        _grid.Invalidate();
    }

    // "Mapped" means OpcodeCatalog knows a protobuf type for it, not merely a name: the named-only
    // entries still fall back to the generic wire-format dump, so they are exactly what is left to
    // identify.
    private static bool HasMappedMessage(ushort code) =>
        OpcodeCatalog.TryGet(code, out var info) && info.MessageType is not null;

    private void OnCopyOpcodesClick(object? sender, EventArgs e)
    {
        // Reads the filtered rows rather than everything loaded, so direction/session/opcode
        // filters narrow the list as well.
        var opcodes = _filteredIndices
            .Select(index => _all[index].Code)
            .Where(code => !HasMappedMessage(code))
            .Distinct()
            .Order()
            .ToList();

        if (opcodes.Count == 0)
        {
            _statusLabel.Text = "Nenhum opcode sem mensagem mapeada na seleção atual.";
            return;
        }

        try
        {
            Clipboard.SetText(string.Join(",", opcodes));
            _statusLabel.Text = $"{opcodes.Count} opcode(s) sem mensagem copiado(s).";
        }
        catch (ExternalException ex)
        {
            // Another process can be holding the clipboard open; not worth taking the app down.
            _statusLabel.Text = $"Não foi possível copiar: {ex.Message}";
        }
    }

    private void OnCellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _filteredIndices.Count)
        {
            return;
        }

        var originalIndex = _filteredIndices[e.RowIndex];
        var packet = _all[originalIndex];

        e.Value = e.ColumnIndex switch
        {
            0 => originalIndex + 1,
            1 => packet.Timestamp.LocalDateTime.ToString("HH:mm:ss.fff"),
            2 => packet.SessionLabel,
            3 => packet.Direction == PacketDirection.ClientToServer ? ClientToServerLabel : ServerToClientLabel,
            4 => packet.Code,
            5 => packet.OpcodeName,
            6 => packet.Length,
            7 => packet.ChecksumOk ? "OK" : "MISMATCH",
            8 => Preview(GetFormattedBody(originalIndex)),
            _ => null,
        };
    }

    // Colour stays on the two columns that carry a verdict (direction, checksum) instead of tinting
    // whole rows: in a list this dense, full-row colour drowns out the selection.
    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _filteredIndices.Count || _grid.Rows[e.RowIndex].Selected)
        {
            return;
        }

        var packet = _all[_filteredIndices[e.RowIndex]];

        switch (e.ColumnIndex)
        {
            case 3:
                e.CellStyle.ForeColor = packet.Direction == PacketDirection.ClientToServer
                    ? ClientToServerColor
                    : ServerToClientColor;
                break;

            case 7 when !packet.ChecksumOk:
                e.CellStyle.ForeColor = MismatchColor;
                e.CellStyle.Font = _boldCellFont;
                break;

            case 5 when !HasMappedMessage(packet.Code):
                e.CellStyle.ForeColor = FieldTypeColor;
                break;
        }
    }

    private static string Preview(string formatted)
    {
        const int maxLength = 150;

        var singleLine = formatted.Replace('\n', ' ').Replace('\r', ' ');

        return singleLine.Length > maxLength ? singleLine[..maxLength] + "..." : singleLine;
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index >= _filteredIndices.Count)
        {
            _summaryBox.Text = "";
            _detailTree.Nodes.Clear();
            return;
        }

        var originalIndex = _filteredIndices[_grid.CurrentRow.Index];
        var packet = _all[originalIndex];
        var direction = packet.Direction == PacketDirection.ClientToServer ? ClientToServerLabel : ServerToClientLabel;

        _summaryBox.Text =
            $"{packet.Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}\r\n" +
            $"{packet.SessionLabel} {direction} code {packet.Code} ({packet.OpcodeName}), {packet.Length} bytes, checksum {(packet.ChecksumOk ? "OK" : "MISMATCH")}\r\n\r\n" +
            $"{FormatHexDump(packet.Body)}";

        var root = PacketBodyFormatter.ParseTree(packet.Code, packet.Body);

        _detailTree.BeginUpdate();
        _detailTree.Nodes.Clear();

        var rootNode = BuildTreeNode(root);
        _detailTree.Nodes.Add(rootNode);
        _detailTree.ExpandAll();

        _detailTree.EndUpdate();
    }

    // Offset + 16 bytes + ASCII, the layout every other packet tool uses: a single unbroken hex
    // string makes counting to a field offset by hand impossible.
    private static string FormatHexDump(ReadOnlySpan<byte> body)
    {
        const int bytesPerLine = 16;

        if (body.Length == 0)
        {
            return "(sem corpo)";
        }

        var builder = new System.Text.StringBuilder(body.Length / bytesPerLine * 78 + 78);

        for (var offset = 0; offset < body.Length; offset += bytesPerLine)
        {
            var line = body.Slice(offset, Math.Min(bytesPerLine, body.Length - offset));

            builder.Append($"{offset:X4}  ");

            for (var i = 0; i < bytesPerLine; i++)
            {
                builder.Append(i < line.Length ? $"{line[i]:X2} " : "   ");

                if (i == bytesPerLine / 2 - 1)
                {
                    builder.Append(' ');
                }
            }

            builder.Append(' ');

            foreach (var value in line)
            {
                builder.Append(value is >= 0x20 and < 0x7F ? (char)value : '.');
            }

            builder.Append("\r\n");
        }

        return builder.ToString();
    }

    private static TreeNode BuildTreeNode(FormattedNode node)
    {
        var treeNode = new TreeNode(node.Name) { Tag = node };

        foreach (var child in node.Children)
        {
            treeNode.Nodes.Add(BuildTreeNode(child));
        }

        return treeNode;
    }

    // Plain TreeView only draws one string per node - owner-drawing lets field name, type, and
    // value be styled distinctly (bold/gray/blue) instead of one flat line of text, which is the
    // whole point of showing this as a tree instead of the old block of text.
    private void OnDrawTreeNode(object? sender, DrawTreeNodeEventArgs e)
    {
        if (e.Node?.Tag is not FormattedNode node)
        {
            e.DrawDefault = true;
            return;
        }

        var selected = (e.State & TreeNodeStates.Selected) != 0;
        var bounds = e.Bounds;

        using (var background = new SolidBrush(selected ? SelectionColor : _detailTree.BackColor))
        {
            e.Graphics.FillRectangle(background, bounds);
        }

        var nameColor = selected ? Color.White : FieldNameColor;
        var typeColor = selected ? Color.White : FieldTypeColor;
        var valueColor = selected ? Color.White : FieldValueColor;

        var x = bounds.Left;

        x += DrawSegment(e.Graphics, node.Name, _nodeNameFont, nameColor, x, bounds.Top);

        if (!string.IsNullOrEmpty(node.TypeLabel))
        {
            x += DrawSegment(e.Graphics, $"  ({node.TypeLabel})", _nodeTypeFont, typeColor, x, bounds.Top);
        }

        if (!string.IsNullOrEmpty(node.Value))
        {
            DrawSegment(e.Graphics, $"  = {node.Value}", _detailTree.Font, valueColor, x, bounds.Top);
        }
    }

    private static int DrawSegment(Graphics graphics, string text, Font font, Color color, int x, int y)
    {
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

        TextRenderer.DrawText(graphics, text, font, new Point(x, y), color, flags);

        return TextRenderer.MeasureText(graphics, text, font, Size.Empty, flags).Width;
    }

    // Formatting a protobuf body (typed decode or the generic wire-format walk) costs real time on
    // a large capture - only pay it for rows actually shown as a preview or opened in detail, and
    // only once per row, keyed by the stable index into _all (not the filtered row index, which
    // shifts every time a filter changes).
    private string GetFormattedBody(int originalIndex)
    {
        if (_formattedBodyCache.TryGetValue(originalIndex, out var cached))
        {
            return cached;
        }

        var packet = _all[originalIndex];
        var formatted = PacketBodyFormatter.Format(packet.Code, packet.Body);

        _formattedBodyCache[originalIndex] = formatted;

        return formatted;
    }
}
