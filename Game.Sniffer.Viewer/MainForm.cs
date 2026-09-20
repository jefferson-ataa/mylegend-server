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

    private readonly Button _openButton = new() { Text = "Abrir .pcap...", AutoSize = true, Margin = new Padding(3) };
    private readonly Label _statusLabel = new() { Text = "Nenhum arquivo aberto.", AutoSize = true, Margin = new Padding(9, 9, 3, 3) };
    private readonly TextBox _opcodeFilterBox = new() { Width = 180, Margin = new Padding(3) };
    private readonly ComboBox _directionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Margin = new Padding(3) };
    private readonly ComboBox _sessionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(3) };
    private readonly CheckBox _checksumOnlyCheckBox = new() { Text = "Só checksum inválido", AutoSize = true, Margin = new Padding(9, 6, 3, 3) };
    private readonly CheckBox _unmappedOnlyCheckBox = new() { Text = "Só sem mensagem mapeada", AutoSize = true, Margin = new Padding(9, 6, 3, 3) };
    private readonly Button _copyOpcodesButton = new() { Text = "Copiar opcodes sem mensagem", AutoSize = true, Margin = new Padding(9, 3, 3, 3) };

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
    };

    // Header line + hex dump for the selected packet - not hierarchical data, so plain text is
    // the right fit; the decoded body itself is the tree below.
    private readonly TextBox _summaryBox = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        Font = new Font(FontFamily.GenericMonospace, 9),
    };

    private readonly TreeView _detailTree = new()
    {
        Dock = DockStyle.Fill,
        HideSelection = false,
        DrawMode = TreeViewDrawMode.OwnerDrawText,
        Font = new Font(FontFamily.GenericMonospace, 9),
    };

    private readonly Dictionary<int, string> _formattedBodyCache = new();

    private IReadOnlyList<ObservedPacket> _all = [];
    private List<int> _filteredIndices = [];

    public MainForm()
    {
        Text = "Game.Sniffer.Viewer";
        Width = 1200;
        Height = 800;

        BuildLayout();
        WireEvents();
        PopulateStaticFilterOptions();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };

        toolbar.Controls.AddRange(
        [
            _openButton,
            new Label { Text = "Opcode:", AutoSize = true, Margin = new Padding(12, 9, 0, 3) },
            _opcodeFilterBox,
            new Label { Text = "Direção:", AutoSize = true, Margin = new Padding(9, 9, 0, 3) },
            _directionFilter,
            new Label { Text = "Sessão:", AutoSize = true, Margin = new Padding(9, 9, 0, 3) },
            _sessionFilter,
            _checksumOnlyCheckBox,
            _unmappedOnlyCheckBox,
            _copyOpcodesButton,
        ]);

        var statusBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        statusBar.Controls.Add(_statusLabel);

        var detailSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 110,
        };

        detailSplit.Panel1.Controls.Add(_summaryBox);
        detailSplit.Panel2.Controls.Add(_detailTree);

        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 450,
        };

        splitContainer.Panel1.Controls.Add(_grid);
        splitContainer.Panel2.Controls.Add(detailSplit);

        Controls.Add(splitContainer);
        Controls.Add(statusBar);
        Controls.Add(toolbar);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Index", HeaderText = "#", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Time", HeaderText = "Hora", Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Session", HeaderText = "Sessão", Width = 150 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Direction", HeaderText = "Dir", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Code", HeaderText = "Código", Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Nome", Width = 170 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Length", HeaderText = "Tamanho", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Checksum", HeaderText = "Checksum", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Preview",
            HeaderText = "Prévia",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
        });
    }

    private void WireEvents()
    {
        _openButton.Click += OnOpenButtonClick;
        _grid.CellValueNeeded += OnCellValueNeeded;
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
            $"Hex: {Convert.ToHexString(packet.Body)}";

        var root = PacketBodyFormatter.ParseTree(packet.Code, packet.Body);

        _detailTree.BeginUpdate();
        _detailTree.Nodes.Clear();

        var rootNode = BuildTreeNode(root);
        _detailTree.Nodes.Add(rootNode);
        rootNode.Expand();

        _detailTree.EndUpdate();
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

        using (var background = new SolidBrush(selected ? SystemColors.Highlight : SystemColors.Window))
        {
            e.Graphics.FillRectangle(background, bounds);
        }

        var nameColor = selected ? SystemColors.HighlightText : Color.Black;
        var typeColor = selected ? SystemColors.HighlightText : Color.Gray;
        var valueColor = selected ? SystemColors.HighlightText : Color.DarkBlue;

        using var nameFont = new Font(_detailTree.Font, FontStyle.Bold);
        using var typeFont = new Font(_detailTree.Font, FontStyle.Italic);

        var x = bounds.Left;

        x += DrawSegment(e.Graphics, node.Name, nameFont, nameColor, x, bounds.Top);

        if (!string.IsNullOrEmpty(node.TypeLabel))
        {
            x += DrawSegment(e.Graphics, $"  ({node.TypeLabel})", typeFont, typeColor, x, bounds.Top);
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
