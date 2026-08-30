using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LlamaCppConfigurator;

public class MainForm : Form
{
    // ===== 路径配置 =====
    private TextBox _txtLlamaFolder = new();
    private TextBox _txtModel = new();
    private TextBox _txtMmproj = new();
    private CheckBox _chkMmproj = new();
    private Font _mmprojStrikeFont = null!;   // mmproj 复选框文字删除线样式（启用态=原字体；禁用态=Strikeout）
    private Button _btnBrowseLlama = new();
    private Button _btnBrowseModel = new();
    private Button _btnBrowseMmproj = new();

    // ===== 配置管理 =====
    private TextBox _txtConfigName = new();
    private Button _btnSave = new();
    private ComboBox _cboConfigs = new();
    private Button _btnLoad = new();
    private Button _btnDelete = new();

    // ===== 参数区 =====
    private Panel _scrollParams = new();
    private readonly Dictionary<string, (CheckBox chk, Control? valueCtl)> _ui = new();

    // ===== 输出区 =====
    private TextBox _txtOutput = new();
    private Label _lblStatus = new();

    // ===== 系统状态区 =====
    private Label _lblMem = new();
    private Label _lblGpu = new();
    private int _sysAppliedCards = 1;   // 系统状态组动态高度基准（单卡=100px），避免 2s 刷新反复抖动
    private TableLayoutPanel _tlp = null!;   // 提升为字段，供动态加高方法访问
    private System.Windows.Forms.Timer _sysTimer = new();

    // ===== 底部按钮 =====
    private Button _btnStart = new();
    private Button _btnStop = new();
    private Button _btnClose = new();

    private readonly ToolTip _toolTip = new();
    private readonly ProcessRunner _runner = new();
    private string? _currentConfigName;

    public MainForm()
    {
        Text = "llama.cpp 参数配置器";
        AutoScaleDimensions = new SizeF(96F, 96F);   // 96 DPI 设计基准；PerMonitorV2 下窗口迁至高 DPI 屏幕时按比例整体缩放，字体不再被切
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1170, 950);   // 初始宽度 +100（1070→1170），窗高保持 950
        MinimumSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);

        BuildUi();
        WireEvents();

        // 首次启动写入默认配置，并自动加载上次配置
        ConfigManager.EnsureDefault();
        LoadConfig(ConfigManager.GetLastConfig());
    }

    // ---------------------------------------------------------------- UI 构建
    private void BuildUi()
    {
        // 布局分层：单一 TableLayoutPanel，8 行显式像素行，精确命中给定的目标坐标（ClientHeight=792）：
        // row0=70 配置管理 [0, 70]
        // row1=15 间隙
        // row2=140 路径配置 [85, 225]
        // row3=15 间隙
        // row4=305 参数配置 [240, 545]
        // row5=15 间隙
        // row6=30 按钮+状态 [560, 590]（留 10px 缝，高=600-560-10=30）
        // row7=100% llama.cpp 输出 [600, 吸底]（吸收 792-600=192px）
        // 组高规则 = 下一组Y - 本组Y - 缝（前3组留15缝，按钮组留10缝）；左右各留 8px（tlp.Padding 左右），上下贴边对齐 Y 起点。
        var tlp = _tlp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 10,                                // +2 行（系统状态 + 缝）
            Padding = new Padding(8, 0, 8, 0),
        };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        // 原 5 组坐标完全保持（配置0/路径85/参数240/按钮520/输出690 吸底），插入系统状态组于 [600, 680]（高 80 + 上方缝 10）
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));   // 配置管理 [0, 70]
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 15F));   // 间隙
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 140F));  // 路径配置 [85, 225]
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 15F));   // 间隙
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 305F));  // 参数配置 [240, 545]
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 15F));   // 间隙
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));   // 按钮+状态 [560, 590] 留 10px 缝
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 10F));   // 间隙
        tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));  // 系统状态[600, 700] 高 80→100
        tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // llama.cpp 输出 [690, 吸底]

        // ---- 路径配置 ----
        // 路径组原本用 GroupBox，但 WinForms 的 GroupBox 没有公开 AutoSize 属性，Dock=Fill 时容器高度被锁定在 ~100px，
        // 子控件 3 行塞不下第 3 行（mmproj 被裁掉）。改用 Panel + 自绘标题，AutoSize 链完整打通。
        var pnlPath = new Panel
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(8, 0, 8, 8),
        };
        var lblPathTitle = new Label
        {
            Text = "路径配置",
            Dock = DockStyle.Top,
            Height = 26,   // v39：22→26，+4px 余量
            Font = new System.Drawing.Font(Font, System.Drawing.FontStyle.Bold),
            BackColor = SystemColors.ControlLight,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 4),
        };
        var tblPath = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, RowCount = 3 };
        tblPath.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblPath.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblPath.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblPath.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblPath.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblPath.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 行0: llama.cpp 文件夹（启动时自动搜索 server 可执行文件）
        tblPath.Controls.Add(Label("llama.cpp 文件夹"), 0, 0);
        _txtLlamaFolder = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        tblPath.Controls.Add(_txtLlamaFolder, 1, 0);
        _btnBrowseLlama = new Button
        {
            Text = "浏览…",
            AutoSize = false,
            Width = 70,
            Height = 28,   // v39：26→28，+2px 与文本框更协调
            Margin = new Padding(12, 4, 4, 4),
        };
        tblPath.Controls.Add(_btnBrowseLlama, 2, 0);
        // 行1: 模型文件
        tblPath.Controls.Add(Label("模型文件 (.gguf)"), 0, 1);
        _txtModel = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        tblPath.Controls.Add(_txtModel, 1, 1);
        _btnBrowseModel = new Button
        {
            Text = "浏览…",
            AutoSize = false,
            Width = 70,
            Height = 28,   // v39：26→28，+2px 与文本框更协调
            Margin = new Padding(12, 4, 4, 4),
        };
        tblPath.Controls.Add(_btnBrowseModel, 2, 1);
        // 行2: mmproj 投影（多模态模型可选；勾选=启用，文本框可空，空时不传给 llama.cpp）
        // 控件布局：复选框(lbl-mmproj) | TextBox | 浏览…
        // 未勾选时整行禁用，文本框已有路径仍保留，重勾可恢复使用
        _chkMmproj = new CheckBox
        {
            Text = "mmproj 多模态投影",
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0),
        };
        tblPath.Controls.Add(_chkMmproj, 0, 2);
        _txtMmproj = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        tblPath.Controls.Add(_txtMmproj, 1, 2);
        _btnBrowseMmproj = new Button
        {
            Text = "浏览…",
            AutoSize = false,
            Width = 70,
            Height = 28,   // v39：26→28，+2px 与文本框更协调
            Margin = new Padding(12, 4, 4, 4),
        };
        tblPath.Controls.Add(_btnBrowseMmproj, 2, 2);
        // 删除线样式字体（基于 CheckBox 实际字体派生），并立即跑一次联动（默认禁用态：删除线 + 灰显）
        _mmprojStrikeFont = new Font(_chkMmproj.Font, FontStyle.Strikeout);
        ApplyMmprojEnabled();
        pnlPath.Controls.Add(tblPath);              // 先加 tblPath（先 Dock）
        pnlPath.Controls.Add(lblPathTitle);         // 后加标题（Dock=Top 推到 tblPath 上方）
        tlp.Controls.Add(pnlPath, 0, 2);  // 路径配置 row2 [85, 225]

        // ---- 配置管理 ----
        // WinForms 中 Panel.AutoSize 与 Dock 在 Form 顶级层级互斥、行为不可靠，会导致整个配置管理组不渲染；
        // 改用 GroupBox 直接 Dock=Top + 显式 Height 锁死高度，确保可见。
        var gbCfg = new GroupBox
        {
            Text = "配置管理",
            Dock = DockStyle.Fill,                             // 改为 Fill，进 tlp row0（显式 75 由 row 行高控制）
            Height = 75,                                       // 显式：GroupBox 标题 20 + 内边距 8 + FlowLayout 单行 27 ≈ 75（该行 Absolute(75) 控制）
            Padding = new Padding(8, 4, 8, 4),                 // 左/右 8 与 tlp.Padding 对齐
            Margin = new Padding(0),
        };
        var fpCfg = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
        };
        fpCfg.Controls.Add(Label("配置名称"));
        _txtConfigName = new TextBox { Width = 150, Margin = new Padding(0, 3, 12, 0) };
        fpCfg.Controls.Add(_txtConfigName);
        _btnSave = new Button { Text = "保存配置", AutoSize = true, Margin = new Padding(0, 3, 16, 0) };
        fpCfg.Controls.Add(_btnSave);
        fpCfg.Controls.Add(Label("已存配置"));
        _cboConfigs = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 3, 12, 0) };
        fpCfg.Controls.Add(_cboConfigs);
        _btnLoad = new Button { Text = "加载", AutoSize = true, Margin = new Padding(0, 3, 4, 0) };
        fpCfg.Controls.Add(_btnLoad);
        _btnDelete = new Button { Text = "删除", AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
        fpCfg.Controls.Add(_btnDelete);
        gbCfg.Controls.Add(fpCfg);
        // 配置组进 tlp row0

        // ---- 参数配置（可滚动，tlp Row 1，Percent 100 瓜分 tlp 剩余） ----
        var gbParams = new GroupBox { Text = "参数配置（勾选=启用；鼠标悬停查看说明）", Dock = DockStyle.Fill, Padding = new Padding(8) };
        _scrollParams = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        BuildParamControls();
        gbParams.Controls.Add(_scrollParams);
        tlp.Controls.Add(gbParams, 0, 4);  // 参数配置 row4 [240, 545]

        // ---- 输出区（拆出 tlp，放进 pOut Panel，Dock=Bottom 链：Margin-Bottom=30 = 「输出下挪 30px」= 输出底距按钮顶 30px）----
        var gbOut = new GroupBox { Text = "llama.cpp 输出", Dock = DockStyle.Fill, Padding = new Padding(8) };
        _txtOutput = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new System.Drawing.Font("Consolas", 9F),
            BackColor = System.Drawing.Color.Black,        // 黑底，模拟 CLI 窗口效果
            ForeColor = System.Drawing.Color.LightGray,     // 浅灰字，类终端输出
            BorderStyle = BorderStyle.Fixed3D,
            Padding = new Padding(4),                      // 文字不贴边
        };
        gbOut.Controls.Add(_txtOutput);
        var pOut = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 230,                                  // 行高由 tlp Row7(Percent) 决定，此 Height 已被覆盖
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        pOut.Controls.Add(gbOut);

        // ---- 系统状态：左右两列（左=内存 / 右=显存·GPU），插在按钮+状态与输出之间 ----
        // 内存用 P/Invoke GlobalMemoryStatusEx（零依赖）；GPU 用 nvidia-smi（本机已装），2s 刷新 + 1.5s 超时保护
        var gbSys = new GroupBox
        {
            Text = "系统状态",
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 4, 8, 4),
        };
        var tlpSys = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0),
        };
        tlpSys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));   // 左：内存
        tlpSys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));   // 右：显存 / GPU
        tlpSys.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // 左列：内存
        var pMem = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            Padding = new Padding(2),
        };
        pMem.Controls.Add(new Label
        {
            Text = "内存",
            AutoSize = true,
            Font = new System.Drawing.Font(Font, System.Drawing.FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        });
        _lblMem = new Label
        {
            AutoSize = true,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 2),   // v39：底部留 2px，防下伸笔画被裁
            Text = "读取中…",
        };
        pMem.Controls.Add(_lblMem);

        // 右列：显存 / GPU
        var pGpu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            Padding = new Padding(2),
        };
        pGpu.Controls.Add(new Label
        {
            Text = "显存 / GPU",
            AutoSize = true,
            Font = new System.Drawing.Font(Font, System.Drawing.FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        });
        _lblGpu = new Label
        {
            AutoSize = true,
            MaximumSize = new System.Drawing.Size(500, 0),   // 限宽让多卡信息在右列内自动换行
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 2),   // v39：底部留 2px，防下伸笔画被裁
            Text = "读取中…",
        };
        pGpu.Controls.Add(_lblGpu);

        tlpSys.Controls.Add(pMem, 0, 0);
        tlpSys.Controls.Add(pGpu, 1, 0);
        gbSys.Controls.Add(tlpSys);

        // 窗口宽窄变化时同步调整 GPU 列最大宽度，避免文字溢出/裁剪
        tlpSys.Resize += (_, _) =>
        {
            int colW = (tlpSys.ClientSize.Width - 4) / 2;
            _lblGpu.MaximumSize = new System.Drawing.Size(Math.Max(120, colW - 8), 0);
        };

        var pSys = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        pSys.Controls.Add(gbSys);

        // ---- 底部：状态 + 按钮（同 row，中线齐平，拆出 tlp 放进 pBtnBar Dock=Bottom）----
        // 旧版用嵌套 TableLayoutPanel 内 AutoSize=true 把按钮列卡成 ≈34px，
        // 旁边 Label 是 Dock=Fill 撑满 row 全高，垂直中线天然错位。
        // tcb 整体放进 pBtnBar Panel(Dock=Bottom)，Margin-Bottom=25 = 「按钮下挪 25px」= 按钮底距 form 底 25px
        var tlpBtns = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        tlpBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));    // 左：状态 Label
        tlpBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 295F));   // 右：固定宽容纳三按钮
        tlpBtns.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _lblStatus = new Label
        {
            Text = "就绪",
            Dock = DockStyle.Fill,                          // 撑满 col 高度，字垂直居中
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Margin = new Padding(0),
            ForeColor = System.Drawing.Color.Green,         // 就绪 = 绿
        };
        tlpBtns.Controls.Add(_lblStatus, 0, 0);

        _btnStart = new Button { Text = "启动", Width = 90, Height = 30, Margin = new Padding(0) };
        _btnStop  = new Button { Text = "停止", Width = 90, Height = 30, Enabled = false, Margin = new Padding(0) };
        _btnClose = new Button { Text = "关闭", Width = 90, Height = 30, Margin = new Padding(0) };
        var pnlBtns = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 4, 0),
        };
        pnlBtns.Controls.Add(_btnStart);
        pnlBtns.Controls.Add(_btnStop);
        pnlBtns.Controls.Add(_btnClose);
        // 监听 Panel 尺寸变化，手动把按钮摆到右中线（三按钮横排 + 按钮之间 4px 间隔）
        pnlBtns.Resize += (_, _) =>
        {
            int y = (pnlBtns.Height - _btnStart.Height) / 2;
            int x = pnlBtns.Width - 4;
            _btnClose.Location = new Point(x - _btnClose.Width, y);
            _btnStop.Location  = new Point(_btnClose.Left - 4 - _btnStop.Width, y);
            _btnStart.Location = new Point(_btnStop.Left - 4 - _btnStart.Width, y);
        };
        tlpBtns.Controls.Add(pnlBtns, 1, 0);
        var pBtnBar = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 50,                                   // 行高由 tlp Row6=30 决定，此 Height 已被覆盖
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        pBtnBar.Controls.Add(tlpBtns);

        // ---- form.Controls Add：单 TLP 收纳全部 6 组 ----
        // 路径(pnlPath) 与 参数(gbParams) 在其构建处已 tlp.Controls.Add 到 row2 / row4；
        // 此处补加 配置管理(row0) / 按钮+状态(row6) / 系统状态(row8) / 输出(row9)。
        tlp.Controls.Add(gbCfg, 0, 0);    // 配置管理 [0, 70]
        tlp.Controls.Add(pBtnBar, 0, 6);  // 按钮+状态 [560, 590]
        tlp.Controls.Add(pSys, 0, 8);     // 系统状态[600, 680]
        tlp.Controls.Add(pOut, 0, 9);     // llama.cpp 输出 [690, 吸底]
        Controls.Add(tlp);                // 单容器撑满 client
    }

    private static Label Label(string text)
        => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left };

    /// <summary>按 ParamDefs 分组动态生成参数控件（组标题 + 两列复选框/标签/取值框，中间竖线分隔）</summary>
    private void BuildParamControls()
    {
        const int colW = 490;     // 单列宽度
        const int labelW = 210;   // 标签宽度
        const int ctrlW = 200;    // 取值框（文本框/下拉框）宽度（较之前缩小）
        const int rowH = 30;     // v39：+2px 行距，缓解另一台电脑的「压缩感」并给文字余量
        const int headerH = 30;  // v39：+2px
        const int totalW = colW * 2;

        int y = 0;

        foreach (var group in ParamDefs.Groups)
        {
            var header = new Label
            {
                Location = new System.Drawing.Point(0, y),
                Width = totalW,
                Height = headerH,
                Text = "  " + group,
                Font = new System.Drawing.Font(Font, System.Drawing.FontStyle.Bold),
                BackColor = SystemColors.ControlLight,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                BorderStyle = BorderStyle.FixedSingle,
                Tag = "H",
            };
            _scrollParams.Controls.Add(header);
            y += headerH + 4;

            var items = ParamDefs.All.Where(x => x.Group == group).ToList();
            int rows = (items.Count + 1) / 2;   // 向上取整
            int colTop = y;

            // 中间竖线（仅覆盖本组参数行区域，位于两列之间）
            var div = new Panel
            {
                Location = new System.Drawing.Point(colW, colTop),
                Width = 2,
                Height = rows * rowH,
                BackColor = SystemColors.ControlDark,
                Tag = "D",
            };
            _scrollParams.Controls.Add(div);

            for (int i = 0; i < items.Count; i++)
            {
                int col = i % 2;
                int r = i / 2;
                BuildParamRow(items[i], col, col * colW, colTop + r * rowH, labelW, ctrlW, rowH);
            }

            y = colTop + rows * rowH + 6;
        }

        _scrollParams.AutoScrollMinSize = new System.Drawing.Size(totalW + 8, y);
        // 订阅 Resize：窗体拉宽时按 ClientWidth 重算列宽，2 列等宽撑满
        _scrollParams.Resize += (_, _) => RelayoutParams(_scrollParams.ClientSize.Width);
    }

    /// <summary>
    /// 按 _scrollParams 当前 ClientWidth 重新分布 2 列参数控件：
    /// - 文本框/下拉框固定 ctrlFixedW=180，不随列宽变 → 把省出来的像素让给左侧 label
    /// - label 宽度 = colW − chk(28) − gap(6) − ctrlFixedW − gap(6) − btn(70) − gap(4) = colW − ctrlFixedW − 114
    /// - 总公式：chk(28) + gap(4) + lbl + gap(6) + ctrlFixedW(180) + gap(6) + btn(70) = colW
    /// - 视觉顺序：chk ⇨ label ⇨ 取值框 ⇨ 浏览按钮
    /// </summary>
    private void RelayoutParams(int clientW)
    {
        if (clientW <= 0) return;
        const int ctrlFixedW = 180;                            // 取值框固定 180，跟窗体无关
        const int minColW = 420;
        int colW = Math.Max(minColW, (clientW - 2) / 2);       // 减 2 是中间竖线宽
        int labelW = colW - ctrlFixedW - 114;                  // 28 + 6 + ctrlW + 6 + 70 + 4 = 114 的固定开销
        labelW = Math.Max(120, labelW);                        // label 不缩到 120 以下，不然 flag+name 显示不全
        foreach (Control c in _scrollParams.Controls)
        {
            switch (c.Tag)
            {
                case "H": c.Width = colW * 2; break;           // 组标题撑满两列
                case "D": c.Left = colW; break;                // 中间竖线对齐列分割处
                case int col when c is CheckBox:
                    c.Left = col * colW + 6; break;            // chk 左 6
                case int col when c is Label:
                    c.Left = col * colW + 32;                  // 6 + chk(22) + gap(4)
                    c.Width = labelW; break;                   // label 撑开，吃掉多余像素
                case int col when c is ComboBox or TextBox:
                    c.Left = col * colW + 32 + labelW + 6;
                    c.Width = ctrlFixedW; break;               // 固定 180
                case int col when c is Button:
                    c.Left = col * colW + 32 + labelW + 6 + ctrlFixedW + 6; break;
            }
        }
        // 横向 AutoScrollMinSize = 内容宽（两列），不再跟 clientW，否则拉宽后出现水平滚动条
        int h = _scrollParams.AutoScrollMinSize.Height;
        _scrollParams.AutoScrollMinSize = new System.Drawing.Size(colW * 2 + 16, h);
    }

    /// <summary>在指定位置生成单行参数控件（复选框 + 标签 + 文本框/下拉框，HasFileBrowse=true 时再加「浏览…」按钮）</summary>
    private void BuildParamRow(ParamDef p, int col, int x0, int ry, int labelW, int ctrlW, int rowH)
    {
        var chk = new CheckBox
        {
            Location = new System.Drawing.Point(x0 + 6, ry + 4),
            Width = 22,
            Height = 22,   // v39：+2px
            Text = "",
            Tag = col,
        };
        _scrollParams.Controls.Add(chk);

        var lbl = new Label
        {
            Location = new System.Drawing.Point(x0 + 32, ry + 4),   // v39：ry+4 让 22px 高标签在 30px 行内垂直居中
            Width = labelW,
            Height = 22,   // v39：18→22，+4px 余量，另一台电脑字体较高时不再切底
            AutoEllipsis = true,
            Text = $"{p.Flag}  {p.Name}",
            Tag = col,
        };
        _scrollParams.Controls.Add(lbl);

        Control? valueCtl = null;
        int ctrlX = x0 + 32 + labelW + 10;
        if (p.Options != null)
        {
            var cb = new ComboBox
            {
                Location = new System.Drawing.Point(ctrlX, ry + 3),
                Width = ctrlW,
                Height = 24,   // v39：+2px
                DropDownStyle = ComboBoxStyle.DropDownList,
                Tag = col,
            };
            cb.Items.AddRange(p.Options);
            if (!cb.Items.Contains(p.DefaultValue)) cb.Items.Add(p.DefaultValue);
            cb.SelectedItem = p.DefaultValue;
            _scrollParams.Controls.Add(cb);
            valueCtl = cb;
        }
        else if (p.Type == ParamType.Value)
        {
            var txt = new TextBox
            {
                Location = new System.Drawing.Point(ctrlX, ry + 3),
                Width = ctrlW,
                Height = 24,   // v39：+2px
                Text = p.DefaultValue,
                Tag = col,
            };
            _scrollParams.Controls.Add(txt);
            valueCtl = txt;
        }

        // 文件路径型参数在文本框右侧加个「浏览…」按钮
        if (p is { HasFileBrowse: true, Type: ParamType.Value })
        {
            int btnX = ctrlX + ctrlW + 6;
            var btn = new Button
            {
                Text = "浏览…",
                AutoSize = false,
                Width = 70,
                Height = 22,
                Location = new System.Drawing.Point(btnX, ry + 3),
                Tag = col,
            };
            var target = (TextBox)valueCtl!;
            string filter = p.BrowseFilter;
            btn.Click += (_, _) => BrowseFile(target, filter);
            _scrollParams.Controls.Add(btn);
            _toolTip.SetToolTip(btn, "浏览选择文件并把绝对路径写回");
        }

        _toolTip.SetToolTip(chk, p.Comment);
        _toolTip.SetToolTip(lbl, p.Comment);
        if (valueCtl != null) _toolTip.SetToolTip(valueCtl, p.Comment);

        _ui[p.Key] = (chk, valueCtl);
    }

    /// <summary>从取值控件读取文本（文本框/下拉框均适用）</summary>
    private static string GetValue(Control? c) => c switch
    {
        TextBox t => t.Text.Trim(),
        ComboBox b => b.Text.Trim(),
        _ => ""
    };

    /// <summary>向取值控件写入文本；下拉框优先匹配选项，匹配不到则回退到文本</summary>
    private static void SetValue(Control? c, string v)
    {
        if (c is TextBox t) { t.Text = v; return; }
        if (c is ComboBox b)
        {
            b.SelectedItem = b.Items.Contains(v) ? v : null;
            if (b.SelectedItem == null) b.Text = v;
        }
    }

    // ---------------------------------------------------------------- 事件绑定
    private void WireEvents()
    {
        _btnBrowseLlama.Click += (_, _) => BrowseFolder(_txtLlamaFolder);
        _btnBrowseModel.Click += (_, _) => BrowseFile(_txtModel, "GGUF 模型|*.gguf|所有文件|*.*");
        _btnBrowseMmproj.Click += (_, _) => BrowseFile(_txtMmproj, "mmproj 投影文件|*.gguf|所有文件|*.*");
        _chkMmproj.CheckedChanged += (_, _) => ApplyMmprojEnabled();
        _btnSave.Click += (_, _) =>
        {
            var n = _txtConfigName.Text.Trim();
            if (n.Length == 0) n = "default";
            SaveCurrent(n);
        };
        _btnLoad.Click += (_, _) =>
        {
            if (_cboConfigs.SelectedItem != null)
                LoadConfig((string)_cboConfigs.SelectedItem);
        };
        _btnDelete.Click += BtnDelete_Click;
        _btnStart.Click += BtnStart_Click;
        _btnStop.Click += (_, _) =>
        {
            SetStatus("已停止", System.Drawing.Color.Red);   // 点停止立即标红
            _runner.Stop();
        };
        _btnClose.Click += (_, _) => Close();

        FormClosing += MainForm_FormClosing;

        _runner.OutputReceived += line => AppendOutput(line);
        _runner.Exited += () => this.Invoke(() =>
        {
            SetRunningUi(false);
            SetStatus("进程已退出", System.Drawing.Color.Red);
        });

        // 系统状态监视（2s 刷新；Timer 在 UI 线程触发，无需 Invoke）
        _sysTimer.Interval = 2000;
        _sysTimer.Tick += (_, _) => UpdateSystemStats();
        _sysTimer.Start();
        UpdateSystemStats();
    }

    // ---------------------------------------------------------------- 系统状态
    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    private void UpdateSystemStats()
    {
        if (_lblMem.IsDisposed || _lblGpu.IsDisposed) return;

        // ---- 内存 ----
        var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref ms))
        {
            double usedGb = (ms.ullTotalPhys - ms.ullAvailPhys) / 1024.0 / 1024.0 / 1024.0;
            double totalGb = ms.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
            _lblMem.Text = $"{usedGb:F1} / {totalGb:F1} GB（占用 {ms.dwMemoryLoad}%）";
        }
        else
        {
            _lblMem.Text = "读取失败";
        }

        // ---- GPU（nvidia-smi，超时 1.5s 保护） ----
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=index,name,utilization.gpu,memory.used,memory.total,temperature.gpu --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            using var proc = System.Diagnostics.Process.Start(psi)!;
            if (!proc.WaitForExit(1500))
            {
                try { proc.Kill(); } catch { }
                _lblGpu.Text = "读取超时（nvidia-smi 无响应）";
                return;
            }
            string outp = proc.StandardOutput.ReadToEnd().Trim();
            if (string.IsNullOrWhiteSpace(outp))
            {
                _lblGpu.Text = "未检测到 NVIDIA 设备";
                return;
            }
            int gpuCount = 0;
            var sb = new System.Text.StringBuilder();
            foreach (var raw in outp.Split('\n'))
            {
                var p = raw.Split(',');
                if (p.Length < 6) continue;
                string idx = p[0].Trim(), name = p[1].Trim(), util = p[2].Trim();
                string memUsed = p[3].Trim(), memTotal = p[4].Trim(), temp = p[5].Trim();
                double mu = double.Parse(memUsed, System.Globalization.CultureInfo.InvariantCulture);
                double mt = double.Parse(memTotal, System.Globalization.CultureInfo.InvariantCulture);
                sb.AppendLine($"#{idx} {name}  利用率 {util}%  显存 {mu:F0}/{mt:F0} MB  温度 {temp}°C");
                gpuCount++;
            }
            _lblGpu.Text = sb.Length > 0 ? sb.ToString().TrimEnd() : "未检测到 NVIDIA 设备";
            AdjustSysGroupHeight(gpuCount);   // 按实际显卡数动态加高系统状态组 + 窗体
        }
        catch (Exception ex)
        {
            _lblGpu.Text = $"信息不可用（{ex.GetType().Name}）";
        }
    }

    // 系统状态组动态高度——按 N 卡数加高（每多 1 卡 +18px），窗体同步加高；
    // 输出组是 tlp 末行 Percent 吸底，前面绝对行除本组外均固定，故只加高本组+窗体即可，输出区大小不变。
    private void AdjustSysGroupHeight(int gpuCount)
    {
        if (gpuCount <= 0) gpuCount = 1;                       // 无卡/解析失败按基准单卡处理
        if (gpuCount == _sysAppliedCards) return;              // 卡数未变，跳过避免 2s 刷新反复抖动
        int oldExtra = Math.Max(0, _sysAppliedCards - 1) * 18;
        int newExtra = Math.Max(0, gpuCount - 1) * 18;
        int delta = newExtra - oldExtra;
        if (delta != 0 && _tlp.RowStyles.Count > 8)
        {
            _tlp.RowStyles[8].Height = 100 + newExtra;          // 系统状态组行高（基准 100px）
            this.Size = new Size(this.Size.Width, this.Size.Height + delta);
        }
        _sysAppliedCards = gpuCount;
    }

    /// <summary>mmproj 勾选联动：未勾选时禁用文本框/浏览按钮、文字加删除线+灰显；勾选时恢复。
    /// 文本框内容**不被清空**：未勾选但路径已有值的情况下，重勾即可恢复使用</summary>
    private void ApplyMmprojEnabled()
    {
        bool en = _chkMmproj.Checked;
        _txtMmproj.Enabled = en;
        _btnBrowseMmproj.Enabled = en;
        _chkMmproj.Font = en ? Font : _mmprojStrikeFont;
        _chkMmproj.ForeColor = en ? SystemColors.ControlText : SystemColors.GrayText;
    }

    private void BrowseFile(TextBox tb, string filter)
    {
        using var dlg = new OpenFileDialog { Filter = filter, Title = "选择文件" };
        if (tb.Text.Length > 0 && File.Exists(tb.Text))
            dlg.InitialDirectory = Path.GetDirectoryName(tb.Text);
        if (dlg.ShowDialog() == DialogResult.OK)
            tb.Text = dlg.FileName;
    }

    /// <summary>选择文件夹（llama.cpp 所在目录），写入文本框</summary>
    private void BrowseFolder(TextBox tb)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "选择 llama.cpp 所在文件夹",
            ShowNewFolderButton = false,
        };
        if (tb.Text.Length > 0 && Directory.Exists(tb.Text))
            dlg.SelectedPath = tb.Text;
        if (dlg.ShowDialog() == DialogResult.OK)
            tb.Text = dlg.SelectedPath;
    }

    /// <summary>
    /// 在文件夹下自动搜索 server 可执行文件。
    /// 优先 llama-server.exe（独立 server 二进制，无需 serve 子命令）；
    /// 其次 llama.exe（统一多命令入口，需 serve 子命令）。
    /// 返回 (exe 全路径, 是否需要 serve 子命令)；都找不到返回 (null, false)。
    /// </summary>
    private static (string? exe, bool useServe) FindServerExe(string folder)
    {
        if (!Directory.Exists(folder)) return (null, false);
        try
        {
            // 优先独立 server 二进制
            var direct = Directory.EnumerateFiles(folder, "llama-server.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (direct != null) return (direct, false);
            // 其次统一入口 llama.exe
            var unified = Directory.EnumerateFiles(folder, "llama.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (unified != null) return (unified, true);
        }
        catch (Exception ex)
        {
            // 权限不足等异常：当作未找到，让上层报错
            System.Diagnostics.Debug.WriteLine("FindServerExe 异常：" + ex.Message);
        }
        return (null, false);
    }

    // ---------------------------------------------------------------- 配置读写
    private void SaveCurrent(string name)
    {
        var cfg = new AppConfig
        {
            configName = name,
            llamaCppFolder = _txtLlamaFolder.Text.Trim(),
            modelPath = _txtModel.Text.Trim(),
            mmprojPath = _txtMmproj.Text.Trim(),
            mmprojEnabled = _chkMmproj.Checked,
        };
        foreach (var p in ParamDefs.All)
        {
            var ui = _ui[p.Key];
            cfg.Params[p.Key] = new ParamState
            {
                enabled = ui.chk.Checked,
                value = GetValue(ui.valueCtl),
            };
        }
        ConfigManager.Save(name, cfg);
        _currentConfigName = name;
        _txtConfigName.Text = name;
        RefreshCombo(name);
        SetStatus($"已保存配置：{name}", SystemColors.ControlText);
    }

    private void LoadConfig(string name)
    {
        var cfg = ConfigManager.Load(name);
        if (cfg == null) return;

        _txtLlamaFolder.Text = cfg.llamaCppFolder;
        _txtModel.Text = cfg.modelPath;
        _txtMmproj.Text = cfg.mmprojPath ?? "";
        _chkMmproj.Checked = cfg.mmprojEnabled;
        ApplyMmprojEnabled();   // 复位 enable/删除线状态
        foreach (var p in ParamDefs.All)
        {
            var ui = _ui[p.Key];
            if (cfg.Params.TryGetValue(p.Key, out var st))
            {
                ui.chk.Checked = st.enabled;
                SetValue(ui.valueCtl, st.value ?? p.DefaultValue);
            }
            else
            {
                ui.chk.Checked = p.DefaultEnabled;
                SetValue(ui.valueCtl, p.DefaultValue);
            }
        }
        _currentConfigName = name;
        _txtConfigName.Text = name;
        RefreshCombo(name);
    }

    private void RefreshCombo(string? select = null)
    {
        var names = ConfigManager.ListConfigNames();
        _cboConfigs.Items.Clear();
        foreach (var n in names) _cboConfigs.Items.Add(n);
        if (select != null && names.Contains(select))
            _cboConfigs.SelectedItem = select;
        else if (names.Count > 0)
            _cboConfigs.SelectedIndex = 0;
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        var n = _cboConfigs.SelectedItem as string;
        if (n == null) return;
        if (n.Equals("default", System.StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("默认配置（default）不可删除。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show($"确定删除配置「{n}」？此操作不可撤销。", "删除确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        ConfigManager.Delete(n);
        if (_currentConfigName == n) _currentConfigName = null;
        RefreshCombo();
    }

    // ---------------------------------------------------------------- 启动 / 停止
    private void BtnStart_Click(object? sender, EventArgs e)
    {
        var folder = _txtLlamaFolder.Text.Trim();
        var model = _txtModel.Text.Trim();
        if (folder.Length == 0 || !Directory.Exists(folder))
        {
            MessageBox.Show("请先通过「浏览」选择 llama.cpp 所在文件夹。",
                "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        // 自动在文件夹下搜索 server 可执行文件：
        // 优先 llama-server.exe（独立 server 二进制，无需子命令）；
        // 其次 llama.exe（统一入口，需 serve 子命令）。
        var (exe, useServe) = FindServerExe(folder);
        if (exe == null)
        {
            string msg = $"未在文件夹下找到 llama-server.exe 或 llama.exe：\n{folder}";
            AppendOutput("错误：" + msg);
            MessageBox.Show(msg, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (model.Length == 0 || !File.Exists(model))
        {
            MessageBox.Show("请先通过「浏览」选择有效的模型文件（.gguf）。",
                "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var args = BuildArgs(model, useServe);
        // mmproj：勾选 + 路径非空才追加；未勾选或文本框空 = 不传给 llama.cpp
        if (_chkMmproj.Checked)
        {
            var mm = _txtMmproj.Text.Trim();
            if (mm.Length > 0)
            {
                if (!File.Exists(mm))
                {
                    MessageBox.Show("mmproj 投影文件路径无效或不存在：" + mm,
                        "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                args.Add("--mmproj");
                args.Add(mm);
            }
        }
        _txtOutput.Clear();
        AppendOutput("> 启动命令：");
        AppendOutput("> " + exe + " " + string.Join(" ", args));

        try
        {
            _runner.Start(exe, args, Path.GetDirectoryName(model));
        }
        catch (Exception ex)
        {
            AppendOutput("启动失败：" + ex.Message);
            MessageBox.Show("启动失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        SetRunningUi(true);
        SetStatus("运行中…", System.Drawing.Color.Green);
    }

    /// <summary>拼接命令行参数（含 serve 子命令与 --model）</summary>
    private List<string> BuildArgs(string model, bool useServe)
    {
        var args = new List<string>();
        if (useServe) args.Add("serve");   // 统一入口 llama.exe 需加 serve 子命令；独立 llama-server.exe 不需要
        args.Add("--model");
        args.Add(model);
        foreach (var p in ParamDefs.All)
        {
            if (!_ui.TryGetValue(p.Key, out var ui)) continue;

            if (p.Type == ParamType.Value)
            {
                if (!ui.chk.Checked) continue;
                var val = GetValue(ui.valueCtl);
                if (val.Length == 0) continue; // 空值不传该 flag
                args.Add(p.Flag);
                args.Add(val);
            }
            else // bool
            {
                if (ui.chk.Checked)
                {
                    if (!string.IsNullOrEmpty(p.Flag))
                        foreach (var t in p.Flag.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                            args.Add(t);
                }
                else if (!string.IsNullOrEmpty(p.FlagOff))
                {
                    foreach (var t in p.FlagOff.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                        args.Add(t);
                }
            }
        }
        return args;
    }

    private void SetRunningUi(bool running)
    {
        _btnStart.Enabled = !running;
        _btnStop.Enabled = running;
    }

    /// <summary>统一设置状态文本 + 颜色（就绪/运行中=绿，停止/退出=红），跨线程安全</summary>
    private void SetStatus(string text, System.Drawing.Color color)
    {
        if (_lblStatus.InvokeRequired)
        {
            _lblStatus.Invoke(() => SetStatus(text, color));
            return;
        }
        _lblStatus.Text = text;
        _lblStatus.ForeColor = color;
    }

    private void AppendOutput(string line)
    {
        if (_txtOutput.InvokeRequired)
        {
            _txtOutput.Invoke(() => AppendOutput(line));
            return;
        }
        _txtOutput.AppendText(line + Environment.NewLine);
        _txtOutput.ScrollToCaret();
    }

    // ---------------------------------------------------------------- 关闭确认
    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_runner.IsRunning)
            _runner.Stop();

        _sysTimer.Stop();   // 停止系统状态监视，释放 nvidia-smi 进程

        if (!string.IsNullOrEmpty(_currentConfigName))
        {
            var r = MessageBox.Show("是否保存当前配置？", "退出确认",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) { e.Cancel = true; return; }
            if (r == DialogResult.Yes) SaveCurrent(_currentConfigName);
            // No → 直接退出
        }
    }
}
