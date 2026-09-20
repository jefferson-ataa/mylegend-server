using System.Net;

namespace Game.Sniffer.Viewer;

// A saved .pcap file does not say which side was the server - same question the CLI asks via
// Console.ReadLine (Game.Sniffer/Program.cs), just as a small modal dialog instead.
public sealed class ServerEndpointDialog : Form
{
    private readonly TextBox _ipBox = new() { Left = 15, Top = 35, Width = 230 };
    private readonly TextBox _portBox = new() { Left = 15, Top = 85, Width = 230 };

    public ServerEndpointDialog()
    {
        Text = "Endereço do servidor";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(260, 160);

        var ipLabel = new Label { Text = "IP do servidor:", AutoSize = true, Left = 15, Top = 15 };
        var portLabel = new Label { Text = "Porta do servidor:", AutoSize = true, Left = 15, Top = 65 };

        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 90, Top = 120, Width = 75 };
        var cancelButton = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 170, Top = 120, Width = 75 };

        Controls.AddRange([ipLabel, _ipBox, portLabel, _portBox, okButton, cancelButton]);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    public IPEndPoint? Result { get; private set; }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            if (!IPAddress.TryParse(_ipBox.Text.Trim(), out var address) ||
                !ushort.TryParse(_portBox.Text.Trim(), out var port) ||
                port == 0)
            {
                MessageBox.Show(this, "Informe um IP e porta válidos.", "Endereço inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            Result = new IPEndPoint(address, port);
        }

        base.OnFormClosing(e);
    }
}
