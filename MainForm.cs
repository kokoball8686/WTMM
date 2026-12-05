using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace WTMM;

internal sealed class MainForm : Form
{
    private readonly TextBox _gamePath = new();
    private readonly Button _changeFolder = new();
    private readonly TextBox _modsPath = new();
    private readonly Button _changeModsFolder = new();
    private readonly Label _sectionModsDir = new();
    private readonly ListView _mods = new();
    private readonly Button _apply = new();
    private readonly Button _refresh = new();
    private readonly Button _openModsFolder = new();
    private readonly Button _verify = new();
    private readonly Button _restore = new();
    private readonly Button _langKo = new();
    private readonly Button _langEn = new();
    private readonly Label _logo = new();
    private readonly Label _headerTitle = new();
    private readonly Label _safety = new();
    private readonly Label _sectionGame = new();
    private readonly Label _sectionMods = new();
    private readonly Label _sectionInfo = new();
    private readonly Label _status = new();
    private readonly Label _dropHint = new();
    private readonly Label _gameDetected = new();
    private readonly Label _pakDetected = new();
    private readonly Label _formatLabel = new();
    private readonly Label _infoName = new();
    private readonly Label _infoMeta = new();
    private readonly TextBox _infoDesc = new();
    private readonly Label _conflict = new();
    private readonly Label _emptyTitle = new();
    private readonly Label _emptyHint = new();
    private readonly Panel _emptyState = new();
    private readonly Panel _statusDot = new();
    private readonly ToolTip _tips = new();

    private List<ModSlot> _slots = new();
    private IReadOnlyList<ModConflict> _conflicts = Array.Empty<ModConflict>();
    private string? _gameDirectory;
    private bool _busy;
    private bool _suppressCheck;
    private Color _statusColor = Green;

    private static readonly Color Bg = Color.FromArgb(18, 20, 24);
    private static readonly Color PanelBg = Color.FromArgb(27, 30, 36);
    private static readonly Color PanelBg2 = Color.FromArgb(34, 38, 45);
    private static readonly Color Border = Color.FromArgb(59, 65, 76);
    private static readonly Color TextMain = Color.FromArgb(235, 239, 243);
    private static readonly Color TextMuted = Color.FromArgb(158, 168, 180);
    private static readonly Color Accent = Color.FromArgb(105, 207, 215);
    private static readonly Color Green = Color.FromArgb(84, 201, 126);
    private static readonly Color Amber = Color.FromArgb(235, 181, 72);
    private static readonly Color Red = Color.FromArgb(232, 91, 91);

    public MainForm()
    {
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 840);
        ClientSize = new Size(1100, 860);
        BackColor = Bg;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 10F);
        AllowDrop = true;

        BuildUi();
        WireEvents();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        Loc.Set(LauncherCore.GetLanguage() == "en" ? UiLanguage.English : UiLanguage.Korean);
        _gameDirectory = LauncherCore.FindKnownGameDirectory();
        ApplyLocalization();

        if (_gameDirectory is null)
        {
            _gamePath.Text = Loc.T("game.notSelected");
            SetStatus(Loc.T("game.selectPrompt"), StatusKind.Warning);
        }
        else
        {
            _gamePath.Text = _gameDirectory;
            SetStatus(Loc.T("status.ready"), StatusKind.Ready);
        }

        ReloadMods();
    }

    // -------------------- layout --------------------

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(24),
            BackColor = Bg
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildGamePathPanel(), 0, 1);
        root.Controls.Add(BuildModsPanel(), 0, 2);
        root.Controls.Add(BuildInfoPanel(), 0, 3);
        root.Controls.Add(BuildButtonsPanel(), 0, 4);
        root.Controls.Add(BuildStatusPanel(), 0, 5);
    }

    private Control BuildHeader()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Bg };

        _logo.AutoSize = false;
        _logo.Location = new Point(4, 2);
        _logo.Size = new Size(230, 66);
        _logo.TextAlign = ContentAlignment.MiddleLeft;
        _logo.ForeColor = Accent;
        _logo.BackColor = Bg;
        _logo.Font = new Font("Consolas", 38F, FontStyle.Bold);
        _logo.Text = "WTMM";

        _headerTitle.AutoSize = true;
        _headerTitle.Location = new Point(238, 18);
        _headerTitle.TextAlign = ContentAlignment.MiddleLeft;
        _headerTitle.ForeColor = TextMain;
        _headerTitle.BackColor = Bg;
        _headerTitle.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold);

        _safety.AutoSize = true;
        _safety.Location = new Point(6, 74);
        _safety.ForeColor = Color.FromArgb(134, 194, 153);
        _safety.BackColor = Bg;
        _safety.Font = new Font("Segoe UI", 9F);

        StyleButton(_langKo, "한국어", secondary: true);
        StyleButton(_langEn, "English", secondary: true);
        _langKo.Size = new Size(80, 32);
        _langKo.Height = 32;
        _langEn.Size = new Size(80, 32);
        _langEn.Height = 32;
        _langKo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _langEn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _langKo.Margin = new Padding(0);

        void LayoutLanguage()
        {
            _langEn.Top = 16;
            _langKo.Top = 16;
            _langEn.Left = panel.ClientSize.Width - 18 - _langEn.Width;
            _langKo.Left = _langEn.Left - 6 - _langKo.Width;
        }

        panel.Resize += (_, _) => LayoutLanguage();
        LayoutLanguage();

        panel.Controls.Add(_logo);
        panel.Controls.Add(_headerTitle);
        panel.Controls.Add(_safety);
        panel.Controls.Add(_langKo);
        panel.Controls.Add(_langEn);
        return panel;
    }

    private Control BuildGamePathPanel()
    {
        var card = CreateCard();
        _sectionGame.Location = new Point(18, 10);
        _sectionGame.Size = new Size(360, 22);

        _gamePath.ReadOnly = true;
        _gamePath.BorderStyle = BorderStyle.FixedSingle;
        _gamePath.BackColor = PanelBg2;
        _gamePath.ForeColor = TextMain;
        _gamePath.Location = new Point(18, 37);
        _gamePath.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _gamePath.Width = card.Width - 172;

        StyleButton(_changeFolder, "Change Folder", secondary: true);
        _changeFolder.Size = new Size(130, 32);
        _changeFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _changeFolder.Location = new Point(card.Width - 148, 34);

        _gameDetected.AutoSize = true;
        _gameDetected.Location = new Point(19, 72);
        _gameDetected.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);

        _pakDetected.AutoSize = true;
        _pakDetected.Location = new Point(215, 72);
        _pakDetected.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);

        // ---- mods folder row (independent of the game folder) ----
        _sectionModsDir.Location = new Point(18, 100);
        _sectionModsDir.Size = new Size(360, 22);

        _modsPath.ReadOnly = true;
        _modsPath.BorderStyle = BorderStyle.FixedSingle;
        _modsPath.BackColor = PanelBg2;
        _modsPath.ForeColor = TextMain;
        _modsPath.Location = new Point(18, 127);
        _modsPath.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

        StyleButton(_changeModsFolder, "Change Folder", secondary: true);
        _changeModsFolder.Size = new Size(120, 32);
        _changeModsFolder.Top = 125;
        _changeModsFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        StyleButton(_openModsFolder, "Open", secondary: true);
        _openModsFolder.Size = new Size(90, 32);
        _openModsFolder.Top = 125;
        _openModsFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        void LayoutPaths()
        {
            _gamePath.Width = Math.Max(120, card.ClientSize.Width - 184);
            _changeFolder.Left = card.ClientSize.Width - 148;

            _openModsFolder.Left = card.ClientSize.Width - 18 - _openModsFolder.Width;
            _changeModsFolder.Left = _openModsFolder.Left - 6 - _changeModsFolder.Width;
            _modsPath.Width = Math.Max(120, _changeModsFolder.Left - 24);
        }

        card.Resize += (_, _) => LayoutPaths();
        LayoutPaths();

        card.Controls.Add(_sectionGame);
        card.Controls.Add(_gamePath);
        card.Controls.Add(_changeFolder);
        card.Controls.Add(_gameDetected);
        card.Controls.Add(_pakDetected);
        card.Controls.Add(_sectionModsDir);
        card.Controls.Add(_modsPath);
        card.Controls.Add(_changeModsFolder);
        card.Controls.Add(_openModsFolder);
        return card;
    }

    private Control BuildModsPanel()
    {
        var card = CreateCard();
        _sectionMods.Location = new Point(18, 12);
        _sectionMods.Size = new Size(300, 22);

        _dropHint.AutoSize = true;
        _dropHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _dropHint.ForeColor = TextMuted;
        _dropHint.Font = new Font("Segoe UI", 9F);
        _dropHint.Location = new Point(520, 14);

        _mods.View = View.Details;
        _mods.CheckBoxes = true;
        _mods.FullRowSelect = true;
        _mods.MultiSelect = false;
        _mods.HideSelection = false;
        _mods.ShowItemToolTips = true;
        _mods.BorderStyle = BorderStyle.FixedSingle;
        _mods.BackColor = PanelBg2;
        _mods.ForeColor = TextMain;
        _mods.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _mods.Columns.Add("Mod", 430);
        _mods.Columns.Add("Version", 100);
        _mods.Columns.Add("Author", 180);
        _mods.Columns.Add("State", 150);
        _mods.Location = new Point(18, 46);
        _mods.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _mods.Size = new Size(card.Width - 36, card.Height - 64);

        _emptyState.BackColor = PanelBg2;
        _emptyState.Location = _mods.Location;
        _emptyState.Size = _mods.Size;
        _emptyState.Anchor = _mods.Anchor;
        _emptyState.Visible = false;

        _emptyTitle.AutoSize = false;
        _emptyTitle.Dock = DockStyle.Top;
        _emptyTitle.Height = 36;
        _emptyTitle.TextAlign = ContentAlignment.BottomCenter;
        _emptyTitle.ForeColor = TextMain;
        _emptyTitle.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        _emptyTitle.Padding = new Padding(0, 0, 0, 3);

        _emptyHint.AutoSize = false;
        _emptyHint.Dock = DockStyle.Top;
        _emptyHint.Height = 48;
        _emptyHint.TextAlign = ContentAlignment.TopCenter;
        _emptyHint.ForeColor = TextMuted;
        _emptyHint.Font = new Font("Segoe UI", 9.5F);

        var emptyCenter = new Panel { Size = new Size(520, 92), BackColor = PanelBg2 };
        emptyCenter.Controls.Add(_emptyHint);
        emptyCenter.Controls.Add(_emptyTitle);
        _emptyState.Controls.Add(emptyCenter);

        void CenterEmptyState()
        {
            emptyCenter.Left = Math.Max(0, (_emptyState.ClientSize.Width - emptyCenter.Width) / 2);
            emptyCenter.Top = Math.Max(20, (_emptyState.ClientSize.Height - emptyCenter.Height) / 2);
        }
        _emptyState.Resize += (_, _) => CenterEmptyState();
        CenterEmptyState();

        card.Resize += (_, _) =>
        {
            _mods.Size = new Size(Math.Max(300, card.ClientSize.Width - 36), Math.Max(120, card.ClientSize.Height - 64));
            _emptyState.Size = _mods.Size;
            AlignRight(_dropHint, 18);
            LayoutModColumns();
        };

        card.Controls.Add(_sectionMods);
        card.Controls.Add(_dropHint);
        card.Controls.Add(_mods);
        card.Controls.Add(_emptyState);
        _emptyState.BringToFront();
        return card;
    }

    private Control BuildInfoPanel()
    {
        var card = CreateCard();
        _sectionInfo.Location = new Point(18, 10);
        _sectionInfo.Size = new Size(300, 22);

        _infoName.AutoSize = false;
        _infoName.Location = new Point(18, 32);
        _infoName.Size = new Size(card.Width - 300, 20);
        _infoName.ForeColor = TextMain;
        _infoName.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);

        _infoMeta.AutoSize = false;
        _infoMeta.Location = new Point(19, 54);
        _infoMeta.Size = new Size(card.Width - 300, 18);
        _infoMeta.ForeColor = TextMuted;
        _infoMeta.Font = new Font("Segoe UI", 9F);

        _infoDesc.ReadOnly = true;
        _infoDesc.Multiline = true;
        _infoDesc.WordWrap = true;
        _infoDesc.BorderStyle = BorderStyle.None;
        _infoDesc.TabStop = false;
        _infoDesc.BackColor = PanelBg;
        _infoDesc.ForeColor = TextMuted;
        _infoDesc.Font = new Font("Segoe UI", 9F);
        _infoDesc.ScrollBars = ScrollBars.Vertical;
        _infoDesc.Location = new Point(18, 74);
        _infoDesc.Size = new Size(card.Width - 320, 80);

        _conflict.AutoSize = false;
        _conflict.Location = new Point(card.Width - 258, 32);
        _conflict.Size = new Size(240, 88);
        _conflict.TextAlign = ContentAlignment.TopLeft;
        _conflict.Font = new Font("Segoe UI", 8.75F);
        _conflict.ForeColor = Green;

        card.Resize += (_, _) =>
        {
            _infoName.Width = Math.Max(200, card.ClientSize.Width - 300);
            _infoMeta.Width = Math.Max(200, card.ClientSize.Width - 300);
            _infoDesc.Width = Math.Max(200, card.ClientSize.Width - 320);
            _infoDesc.Height = Math.Max(48, card.ClientSize.Height - 84);
            _conflict.Left = card.ClientSize.Width - 258;
        };

        card.Controls.Add(_sectionInfo);
        card.Controls.Add(_infoName);
        card.Controls.Add(_infoMeta);
        card.Controls.Add(_infoDesc);
        card.Controls.Add(_conflict);
        return card;
    }

    private Control BuildButtonsPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Bg,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 17, 0, 10)
        };

        StyleButton(_apply, "Apply Changes", secondary: false);
        StyleButton(_refresh, "Refresh", secondary: true);
        StyleButton(_verify, "Verify Files", secondary: true);
        StyleButton(_restore, "Restore Vanilla", secondary: true, danger: true);

        _apply.Width = 176;
        _refresh.Width = 128;
        _verify.Width = 148;
        _restore.Width = 168;

        panel.Controls.Add(_apply);
        panel.Controls.Add(_refresh);
        panel.Controls.Add(_verify);
        panel.Controls.Add(_restore);
        return panel;
    }

    private Control BuildStatusPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = PanelBg };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, 0, 0, panel.ClientSize.Width, 0);
        };

        _statusDot.Size = new Size(12, 12);
        _statusDot.Location = new Point(14, 18);
        _statusDot.BackColor = PanelBg;
        _statusDot.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(_statusColor);
            e.Graphics.FillEllipse(brush, 0, 0, _statusDot.Width - 1, _statusDot.Height - 1);
        };

        _status.AutoSize = false;
        _status.Location = new Point(34, 10);
        _status.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _status.Size = new Size(850, 30);
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = TextMuted;

        _formatLabel.AutoSize = true;
        _formatLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _formatLabel.ForeColor = TextMuted;
        _formatLabel.Location = new Point(panel.Width - 300, 15);

        panel.Resize += (_, _) =>
        {
            _status.Width = Math.Max(200, panel.ClientSize.Width - 350);
            AlignRight(_formatLabel, 14);
        };

        panel.Controls.Add(_statusDot);
        panel.Controls.Add(_status);
        panel.Controls.Add(_formatLabel);
        return panel;
    }

    private Panel CreateCard()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = PanelBg, Margin = new Padding(0, 6, 0, 6) };
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, p.ClientSize.Width - 1, p.ClientSize.Height - 1);
        };
        return p;
    }

    private static Label CreateSectionTitle(string text) => new()
    {
        Text = text,
        ForeColor = Color.FromArgb(218, 225, 231),
        Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
        AutoSize = false,
        TextAlign = ContentAlignment.MiddleLeft
    };

    /// <summary>
    /// Right-align an auto-sized control inside its parent. Must be called after the text changes,
    /// otherwise a longer localized string keeps its old position and gets clipped off the right edge.
    /// </summary>
    private static void AlignRight(Control control, int rightPadding)
    {
        if (control.Parent is not { } parent) return;
        control.Left = Math.Max(0, parent.ClientSize.Width - control.Width - rightPadding);
    }

    /// <summary>
    /// Size the mod list columns so their widths add up to the full client area. Any leftover
    /// pixels show up as a blank vertical strip on the right edge, especially when maximized.
    /// </summary>
    private void LayoutModColumns()
    {
        if (_mods.Columns.Count != 4) return;
        var rows = _mods.Items.Count;
        var rowHeight = _mods.Font.Height + 6;
        var needsVBar = rows > 0 && rows * rowHeight > _mods.ClientSize.Height;
        var usable = _mods.ClientSize.Width - (needsVBar ? SystemInformation.VerticalScrollBarWidth : 2);
        _mods.Columns[0].Width = Math.Max(240, usable - 430);
        _mods.Columns[1].Width = 100;
        _mods.Columns[2].Width = 180;
        _mods.Columns[3].Width = 150;
    }

    private void StyleButton(Button button, string text, bool secondary, bool danger = false)
    {
        button.Text = text;
        button.Height = 46;
        button.Margin = new Padding(0, 0, 12, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.Cursor = Cursors.Hand;
        button.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        button.ForeColor = TextMain;

        if (danger)
        {
            button.BackColor = Color.FromArgb(78, 38, 42);
            button.FlatAppearance.BorderColor = Color.FromArgb(135, 62, 68);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(98, 44, 50);
        }
        else if (secondary)
        {
            button.BackColor = PanelBg2;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(47, 52, 61);
        }
        else
        {
            button.BackColor = Color.FromArgb(39, 104, 110);
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(47, 126, 133);
        }
    }

    private void WireEvents()
    {
        _changeFolder.Click += (_, _) => ChangeGameFolder();
        _changeModsFolder.Click += (_, _) => ChangeModsFolder();
        _apply.Click += async (_, _) => await ApplyChangesAsync();
        _refresh.Click += (_, _) => ReloadMods();
        _openModsFolder.Click += (_, _) => OpenModsFolder();
        _verify.Click += async (_, _) => await VerifyAsync();
        _restore.Click += async (_, _) => await RestoreAsync();
        _langKo.Click += (_, _) => SetLanguage(UiLanguage.Korean);
        _langEn.Click += (_, _) => SetLanguage(UiLanguage.English);

        _mods.ItemChecked += OnModItemChecked;
        _mods.SelectedIndexChanged += (_, _) => UpdateSelectedInfo();

        DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                var files = (string[]?)e.Data.GetData(DataFormats.FileDrop);
                if (files is not null && files.Any(f => f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                    e.Effect = DragDropEffects.Copy;
            }
        };

        DragDrop += (_, e) =>
        {
            var files = (string[]?)e.Data?.GetData(DataFormats.FileDrop);
            if (files is not null) ImportDroppedPackages(files);
        };

        _tips.SetToolTip(_apply, Loc.T("status.busyApplying"));
        _tips.SetToolTip(_restore, Loc.T("dlg.restore.text"));
        _tips.SetToolTip(_openModsFolder, Loc.T("mods.dropHint"));
    }

    // -------------------- localization --------------------

    private void ApplyLocalization()
    {
        Text = $"{Loc.T("app.title")} v{LauncherCore.LauncherVersion}";
        _headerTitle.Text = $"{Loc.T("header.title")}   •   v{LauncherCore.LauncherVersion}";
        _safety.Text = Loc.T("header.safety");
        _sectionGame.Text = Loc.T("section.game");
        _sectionModsDir.Text = Loc.T("section.modsFolder");
        _sectionMods.Text = Loc.T("section.mods");
        _sectionInfo.Text = Loc.T("section.info");
        _formatLabel.Text = Loc.T("status.format");
        _apply.Text = Loc.T("btn.apply");
        _refresh.Text = Loc.T("btn.refresh");
        _openModsFolder.Text = Loc.T("btn.open");
        _changeModsFolder.Text = Loc.T("btn.changeFolder");
        _verify.Text = Loc.T("btn.verify");
        _restore.Text = Loc.T("btn.restore");
        _changeFolder.Text = Loc.T("btn.changeFolder");
        UpdateLanguageButtons();
        _dropHint.Text = Loc.T("mods.dropHint");
        _emptyTitle.Text = Loc.T("mods.empty.title");
        _emptyHint.Text = Loc.T("mods.empty.hint");
        if (_mods.Columns.Count == 4)
        {
            _mods.Columns[0].Text = Loc.T("col.mod");
            _mods.Columns[1].Text = Loc.T("col.version");
            _mods.Columns[2].Text = Loc.T("col.author");
            _mods.Columns[3].Text = Loc.T("col.state");
        }

        AlignRight(_dropHint, 18);
        AlignRight(_formatLabel, 14);
        UpdateGameDetection();
        UpdateModsPath();
    }

    private void UpdateLanguageButtons()
    {
        var korean = Loc.Current == UiLanguage.Korean;
        StyleLanguageButton(_langKo, korean);
        StyleLanguageButton(_langEn, !korean);
        _tips.SetToolTip(_langKo, "한국어로 표시");
        _tips.SetToolTip(_langEn, "Display in English");
    }

    private void StyleLanguageButton(Button button, bool active)
    {
        if (active)
        {
            button.BackColor = Color.FromArgb(39, 104, 110);
            button.ForeColor = TextMain;
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(47, 126, 133);
        }
        else
        {
            button.BackColor = PanelBg2;
            button.ForeColor = TextMuted;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(47, 52, 61);
        }
    }

    private void SetLanguage(UiLanguage language)
    {
        if (Loc.Current == language) return;
        Loc.Set(language);
        LauncherCore.SetLanguage(language == UiLanguage.Korean ? "ko" : "en");
        ApplyLocalization();
        ReloadMods();
        SetStatus(Loc.T("status.ready"), StatusKind.Ready);
    }

    // -------------------- actions --------------------

    private void ChangeGameFolder()
    {
        if (_busy) return;
        using var dialog = new FolderBrowserDialog
        {
            Description = Loc.T("section.game"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
            SelectedPath = _gameDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            LauncherCore.SetGameDirectory(dialog.SelectedPath);
            _gameDirectory = Path.GetFullPath(dialog.SelectedPath);
            _gamePath.Text = _gameDirectory;
            ReloadMods();
            SetStatus(Loc.T("status.folderSelected"), StatusKind.Success);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ChangeModsFolder()
    {
        if (_busy) return;
        using var dialog = new FolderBrowserDialog
        {
            Description = Loc.T("section.modsFolder"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = LauncherCore.GetModsFolder()
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            LauncherCore.SetModsDirectory(dialog.SelectedPath);
            UpdateModsPath();
            ReloadMods();
            SetStatus(Loc.T("status.modsFolderSelected"), StatusKind.Success);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void UpdateModsPath() => _modsPath.Text = LauncherCore.GetModsFolder();

    private void OpenModsFolder()
    {
        try
        {
            var folder = LauncherCore.EnsureModsFolder();
            Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
            ReloadMods();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ImportDroppedPackages(IEnumerable<string> files)
    {
        if (!EnsureGameSelected()) return;
        try
        {
            var folder = LauncherCore.EnsureModsFolder();
            var count = 0;
            foreach (var file in files)
            {
                if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                var destination = Path.Combine(folder, Path.GetFileName(file));
                if (Path.GetFullPath(file).Equals(destination, StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(file, destination, overwrite: true);
                count++;
            }
            ReloadMods();
            if (count > 0) SetStatus(Loc.T("status.scanned", _slots.Count), StatusKind.Success);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async Task ApplyChangesAsync()
    {
        if (!EnsureGameSelected()) return;

        var enabledSlots = _slots
            .Where(s => s.Enabled && string.IsNullOrEmpty(s.Error) && !string.IsNullOrWhiteSpace(s.PackagePath))
            .ToList();
        var enabledPaths = enabledSlots.Select(s => s.PackagePath).ToList();

        // Mods that are already applied but no longer have a source ZIP in the mods folder stay
        // ticked and must be carried over instead of being silently uninstalled by Apply.
        var retainIds = _slots
            .Where(s => s.Enabled && string.IsNullOrEmpty(s.Error) && string.IsNullOrWhiteSpace(s.PackagePath))
            .Select(s => s.Id)
            .ToList();

        // Applied mods that are neither ticked now nor kept as ghost rows will be removed by this
        // apply, so the confirmation notice can list exactly what is about to leave the game.
        var enabledIds = new HashSet<string>(enabledSlots.Select(s => s.Id), StringComparer.OrdinalIgnoreCase);
        var retainedIds = new HashSet<string>(retainIds, StringComparer.OrdinalIgnoreCase);
        var toRemove = LauncherCore.GetInstalledMods(_gameDirectory!)
            .Where(m => !enabledIds.Contains(m.Id) && !retainedIds.Contains(m.Id))
            .ToList();

        if (enabledSlots.Count == 0 && toRemove.Count == 0)
        {
            MessageBox.Show(this, Loc.T("status.noChanges"), Loc.T("dlg.noChanges.title"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_conflicts.Count > 0)
        {
            var text = string.Join("\n", _conflicts
                .Select(c => Loc.T("conflict.line", c.Target, string.Join(", ", c.ModNames))));
            var answer = MessageBox.Show(this,
                Loc.T("dlg.conflict.text", text),
                Loc.T("dlg.conflict.title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
        }

        var applyNotice = MessageBox.Show(this,
            BuildApplyNotice(enabledSlots, toRemove),
            Loc.T("dlg.apply.title"),
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button1);
        if (applyNotice != DialogResult.OK) return;

        var appliedNames = enabledSlots.Select(s => DisplayName(s.Name, s.Id)).ToList();
        var removedNames = toRemove.Select(m => DisplayName(m.Name, m.Id)).ToList();

        var successText = Loc.T("status.applied", enabledPaths.Count);
        await RunOperationAsync(
            Loc.T("status.busyApplying"),
            () => LauncherCore.ApplyModSet(_gameDirectory!, enabledPaths, retainIds),
            successText,
            () => ShowAppliedNotice(appliedNames, removedNames));
    }

    private static string DisplayName(string name, string id) => string.IsNullOrWhiteSpace(name) ? id : name;

    private static string BuildApplyNotice(IReadOnlyList<ModSlot> toApply, IReadOnlyList<InstalledModState> toRemove)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Loc.T("dlg.apply.intro"));
        sb.AppendLine();
        sb.AppendLine(Loc.T("dlg.apply.willApply", toApply.Count));
        if (toApply.Count == 0) sb.AppendLine(" " + Loc.T("dlg.apply.none"));
        else foreach (var slot in toApply) sb.AppendLine($" • {DisplayName(slot.Name, slot.Id)}  v{slot.Version}".TrimEnd());
        sb.AppendLine();
        sb.AppendLine(Loc.T("dlg.apply.willRemove", toRemove.Count));
        if (toRemove.Count == 0) sb.AppendLine(" " + Loc.T("dlg.apply.none"));
        else foreach (var mod in toRemove) sb.AppendLine($" • {DisplayName(mod.Name, mod.Id)}");
        sb.AppendLine();
        sb.Append(Loc.T("dlg.apply.warning"));
        return sb.ToString();
    }

    private void ShowAppliedNotice(IReadOnlyList<string> applied, IReadOnlyList<string> removed)
    {
        var sb = new StringBuilder();
        sb.AppendLine(removed.Count == 0
            ? Loc.T("dlg.applied.summary", applied.Count)
            : Loc.T("dlg.applied.summaryWithRemoved", applied.Count, removed.Count));
        if (applied.Count > 0) sb.AppendLine(Loc.T("dlg.applied.appliedList", string.Join(", ", applied)));
        if (removed.Count > 0) sb.AppendLine(Loc.T("dlg.applied.removedList", string.Join(", ", removed)));
        sb.AppendLine();
        sb.AppendLine(Loc.T("dlg.applied.restart"));
        sb.Append(Loc.T("dlg.applied.restoreHint"));

        MessageBox.Show(this, sb.ToString(), Loc.T("dlg.applied.title"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task VerifyAsync()
    {
        if (!EnsureGameSelected()) return;
        await RunOperationAsync(
            Loc.T("status.busyVerifying"),
            () => LauncherCore.Verify(_gameDirectory!),
            Loc.T("status.verified"));
    }

    private async Task RestoreAsync()
    {
        if (!EnsureGameSelected()) return;
        var answer = MessageBox.Show(this,
            Loc.T("dlg.restore.text"),
            Loc.T("dlg.restore.title"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        await RunOperationAsync(
            Loc.T("status.busyRestoring"),
            () => LauncherCore.RestoreBaseline(_gameDirectory!),
            Loc.T("status.baselineRestored"));
    }

    private async Task RunOperationAsync(string busyText, Action operation, string successText, Action? onSuccess = null)
    {
        if (_busy) return;
        _busy = true;
        UpdateEnabledState();
        SetStatus(busyText, StatusKind.Busy);
        UseWaitCursor = true;

        try
        {
            await Task.Run(operation);
            ReloadMods();
            SetStatus(successText, StatusKind.Success);
            onSuccess?.Invoke();
        }
        catch (Exception ex)
        {
            SetStatus(Loc.T("status.opStopped"), StatusKind.Error);
            ShowError(ex.Message);
        }
        finally
        {
            UseWaitCursor = false;
            _busy = false;
            UpdateEnabledState();
        }
    }

    // -------------------- list / state --------------------

    private void ReloadMods()
    {
        _suppressCheck = true;
        _mods.BeginUpdate();
        try
        {
            _mods.Items.Clear();
            UpdateGameDetection();

            if (_gameDirectory is null || !LauncherCore.IsValidGameDirectory(_gameDirectory))
            {
                _slots = new List<ModSlot>();
                _emptyState.Visible = true;
                _emptyState.BringToFront();
                UpdateSelectedInfo();
                UpdateConflict();
                return;
            }

            _slots = LauncherCore.ScanMods(_gameDirectory).ToList();

            foreach (var slot in _slots)
            {
                var item = new ListViewItem(string.IsNullOrEmpty(slot.Name) ? slot.FileName : slot.Name) { Tag = slot, Checked = slot.Enabled };
                item.SubItems.Add(slot.Version);
                item.SubItems.Add(slot.Author);
                item.SubItems.Add(StateText(slot));
                item.ForeColor = RowColor(slot);
                if (IsGhost(slot)) item.ToolTipText = Loc.T("mods.ghostHint");
                _mods.Items.Add(item);
            }

            _emptyState.Visible = _mods.Items.Count == 0;
            if (_emptyState.Visible) _emptyState.BringToFront();
            else _mods.BringToFront();
        }
        catch (Exception ex)
        {
            SetStatus(Loc.T("status.stateReadError"), StatusKind.Error);
            ShowError(ex.Message);
        }
        finally
        {
            _mods.EndUpdate();
            LayoutModColumns();
            _suppressCheck = false;
            UpdateSelectedInfo();
            UpdateConflict();
            UpdateEnabledState();
        }
    }

    // Applied mods whose source ZIP is no longer in the mods folder: they can be unticked but not
    // re-supplied from the list, so the row is flagged instead of pretending to be a normal mod.
    private static bool IsGhost(ModSlot slot) => slot.Error is null && string.IsNullOrWhiteSpace(slot.PackagePath);

    private static Color RowColor(ModSlot slot) =>
        slot.Error is not null ? Red : IsGhost(slot) ? Amber : TextMain;

    private string StateText(ModSlot slot)
    {
        if (slot.Error is not null) return Loc.T("state.invalid");
        if (string.IsNullOrWhiteSpace(slot.PackagePath)) return Loc.T("state.appliedNoSource");
        return slot.Enabled ? Loc.T("state.enabled") : Loc.T("state.disabled");
    }

    private void OnModItemChecked(object? sender, ItemCheckedEventArgs e)
    {
        if (_suppressCheck) return;
        if (e.Item.Tag is not ModSlot slot) return;

        if (slot.Error is not null)
        {
            _suppressCheck = true;
            e.Item.Checked = false;
            _suppressCheck = false;
            return;
        }

        slot.Enabled = e.Item.Checked;
        RefreshRow(e.Item, slot);
        UpdateConflict();
        UpdateEnabledState();
    }

    private void RefreshRow(ListViewItem item, ModSlot slot)
    {
        if (item.SubItems.Count < 4) return;
        item.SubItems[3].Text = StateText(slot);
        item.ForeColor = RowColor(slot);
        item.ToolTipText = IsGhost(slot) ? Loc.T("mods.ghostHint") : "";
    }

    private void UpdateSelectedInfo()
    {
        if (_mods.SelectedItems.Count == 1 && _mods.SelectedItems[0].Tag is ModSlot slot)
        {
            _infoName.Text = slot.Error is null
                ? slot.Name
                : string.IsNullOrEmpty(slot.FileName) ? slot.Name : slot.FileName;
            _infoName.ForeColor = slot.Error is null ? TextMain : Red;

            if (slot.Error is not null)
            {
                _infoMeta.Text = Loc.T("state.invalid");
                _infoDesc.Text = slot.Error;
                return;
            }

            var author = string.IsNullOrWhiteSpace(slot.Author) ? "-" : slot.Author;
            _infoMeta.Text = Loc.T("info.meta", slot.Version, author);
            _infoDesc.Text = string.IsNullOrWhiteSpace(slot.Description) ? Loc.T("info.noDescription") : slot.Description;
            return;
        }

        _infoName.Text = Loc.T("info.none");
        _infoName.ForeColor = TextMuted;
        _infoMeta.Text = "";
        _infoDesc.Text = "";
    }

    private void UpdateConflict()
    {
        _conflicts = _gameDirectory is not null && LauncherCore.IsValidGameDirectory(_gameDirectory)
            ? LauncherCore.DetectConflicts(_slots)
            : Array.Empty<ModConflict>();

        if (_conflicts.Count == 0)
        {
            _conflict.Text = Loc.T("conflict.none");
            _conflict.ForeColor = Green;
            return;
        }

        var lines = _conflicts
            .Take(4)
            .Select(c => Loc.T("conflict.line", c.Target, string.Join(", ", c.ModNames)));
        _conflict.Text = Loc.T("conflict.header", _conflicts.Count) + "\n" + string.Join("\n", lines);
        _conflict.ForeColor = Amber;
    }

    private void UpdateGameDetection()
    {
        var folderExists = _gameDirectory is not null && Directory.Exists(_gameDirectory);
        var pakExists = folderExists && File.Exists(Path.Combine(_gameDirectory!, "res.pak"));

        _gameDetected.Text = folderExists ? Loc.T("game.detected") : Loc.T("game.notDetected");
        _gameDetected.ForeColor = folderExists ? Green : Amber;

        _pakDetected.Text = pakExists ? Loc.T("game.pakDetected") : Loc.T("game.pakMissing");
        _pakDetected.ForeColor = pakExists ? Green : Amber;
    }

    private bool EnsureGameSelected()
    {
        if (_gameDirectory is not null && LauncherCore.IsValidGameDirectory(_gameDirectory)) return true;
        MessageBox.Show(this, Loc.T("dlg.gameRequired.text"), Loc.T("dlg.gameRequired.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    private void UpdateEnabledState()
    {
        var gameOk = !_busy && _gameDirectory is not null && LauncherCore.IsValidGameDirectory(_gameDirectory);
        _changeFolder.Enabled = !_busy;
        _changeModsFolder.Enabled = !_busy;
        _openModsFolder.Enabled = !_busy;
        _apply.Enabled = gameOk;
        _refresh.Enabled = gameOk;
        _verify.Enabled = gameOk;
        _restore.Enabled = gameOk;
        _langKo.Enabled = !_busy;
        _langEn.Enabled = !_busy;
    }

    private void SetStatus(string text, StatusKind kind)
    {
        _status.Text = text;
        _status.ForeColor = kind == StatusKind.Error ? Red : TextMuted;
        _statusColor = kind switch
        {
            StatusKind.Success or StatusKind.Ready => Green,
            StatusKind.Warning or StatusKind.Busy => Amber,
            StatusKind.Error => Red,
            _ => TextMuted
        };
        _statusDot.Invalidate();
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "WTMM", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private enum StatusKind
    {
        Ready,
        Success,
        Warning,
        Busy,
        Error
    }
}
