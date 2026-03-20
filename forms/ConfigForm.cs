using System.Text.Json;

namespace FileMover.Forms;

/// <summary>
/// A simple JSON editor form for appsettings.json.
/// Validates and pretty-prints on save, then fires ConfigSaved to reload watchers.
/// </summary>
public class ConfigForm : Form
{
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    private readonly TextBox _editor;
    private readonly string _configPath;

    public event EventHandler? ConfigSaved;

    public ConfigForm()
    {
        _configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        Text = "FileMover - Configuration";
        Size = new Size(1200, 900);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(600, 450);

        _editor = new TextBox
        {
            Multiline = true,
            Dock = DockStyle.Fill,
            Font = new Font("Cascadia Code", 10f, FontStyle.Regular, GraphicsUnit.Point),
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            AcceptsTab = true
        };

        var saveButton = new Button
        {
            Text = "Save",
            Dock = DockStyle.Bottom,
            Height = 36,
            FlatStyle = FlatStyle.Flat
        };
        saveButton.Click += OnSaveClick;

        Controls.Add(_editor);
        Controls.Add(saveButton);

        LoadConfig();
    }

    private void LoadConfig()
    {
        if (!File.Exists(_configPath)) return;

        var doc = JsonDocument.Parse(File.ReadAllText(_configPath));
        _editor.Text = JsonSerializer.Serialize(doc, IndentedJson);
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        try
        {
            var doc = JsonDocument.Parse(_editor.Text);
            var formatted = JsonSerializer.Serialize(doc, IndentedJson);

            File.WriteAllText(_configPath, formatted);
            _editor.Text = formatted;
            ConfigSaved?.Invoke(this, EventArgs.Empty);

            MessageBox.Show("Configuration saved. Watchers reloaded.", "FileMover", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (JsonException ex)
        {
            MessageBox.Show($"Invalid JSON:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
