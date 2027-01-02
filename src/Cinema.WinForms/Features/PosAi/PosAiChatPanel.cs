using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.PosAi;

internal sealed class PosAiChatPanel : UserControl
{
    private static readonly Color HeaderBg = ColorTranslator.FromHtml("#1E293B");
    private static readonly Color PanelBg = ColorTranslator.FromHtml("#F8FAFC");
    private static readonly Color UserBubbleBg = ColorTranslator.FromHtml("#2563EB");
    private static readonly Color BotBubbleBg = Color.White;

    private readonly FlowLayoutPanel feed;
    private readonly TextBox txtInput;
    private readonly Button btnSend;
    private readonly Button btnToggleExpand;
    private readonly List<PosAiChatHistoryItem> history = [];
    private string lastUserPrompt = string.Empty;
    private bool busy;
    private bool expanded;

    // Resize & Drag state (drag header to move freely; drag left/top/top-left to resize)
    private const int ResizeGrip = 7;
    private bool resizingLeft;
    private bool resizingTop;
    private bool dragging;
    private Point dragStartScreen;
    private Point dragStartLocation;
    private Point resizeStartScreen;
    private Rectangle resizeStartBounds;

    internal event Action<string, IReadOnlyList<PosAiChatHistoryItem>>? MessageSubmitted;
    internal event Action<PosAiActionDto>? ActionClicked;
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<bool, string, string, string, Task<bool>>? FeedbackHandler { get; set; }
    internal event EventHandler? CloseRequested;
    internal event EventHandler<bool>? ExpandToggled;
    internal event EventHandler? UserResized;

    internal bool HasCustomSize { get; private set; }
    internal bool HasCustomPosition { get; private set; }

    internal PosAiChatPanel()
    {
        Dock = DockStyle.None;
        Width = 375;
        MinimumSize = new Size(300, 320);
        BackColor = PanelBg;
        Visible = false;
        Padding = new Padding(5, 5, 1, 1);
        Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, ClientRectangle, UiTheme.Border, ButtonBorderStyle.Solid);

        // 1. Header
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = HeaderBg,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(12, 8, 8, 8)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34F));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var lblTitle = new Label
        {
            Text = "🍿 Bé Bắp POS",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.SizeAll
        };
        var lblSubtitle = new Label
        {
            Text = "Kéo tiêu đề để di chuyển · Kéo viền chỉnh cỡ",
            ForeColor = UiTheme.SidebarText,
            Font = UiTheme.Small,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.SizeAll
        };
        titleStack.Controls.Add(lblTitle, 0, 0);
        titleStack.Controls.Add(lblSubtitle, 0, 1);

        // Allow dragging the entire chatbox by its header or title labels
        WireDragHandle(header);
        WireDragHandle(titleStack);
        WireDragHandle(lblTitle);
        WireDragHandle(lblSubtitle);

        var btnReset = CreateHeaderIconButton("↺", "Cuộc trò chuyện mới");
        btnReset.Click += (_, _) => ResetConversation();

        btnToggleExpand = CreateHeaderIconButton("⤢", "Phóng to / Thu nhỏ");
        btnToggleExpand.Click += (_, _) =>
        {
            expanded = !expanded;
            HasCustomSize = false;
            HasCustomPosition = false;
            btnToggleExpand.Text = expanded ? "⤡" : "⤢";
            ExpandToggled?.Invoke(this, expanded);
        };

        var btnClose = CreateHeaderIconButton("✕", "Đóng trợ lý (F9)");
        btnClose.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

        header.Controls.Add(titleStack, 0, 0);
        header.Controls.Add(btnReset, 1, 0);
        header.Controls.Add(btnToggleExpand, 2, 0);
        header.Controls.Add(btnClose, 3, 0);

        // 2. Quick Prompts bar
        var quickBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Padding = new Padding(10, 6, 10, 4),
            WrapContents = true
        };
        foreach (string chipText in new[] { "Suất sắp chiếu", "Tình hình ca hiện tại", "Chính sách hoàn vé", "Quy trình soát vé" })
        {
            var chip = new Button
            {
                Text = chipText,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(239, 246, 255),
                ForeColor = UiTheme.Primary,
                Font = new Font("Segoe UI", 8.2F, FontStyle.Regular),
                Cursor = Cursors.Hand,
                Padding = new Padding(6, 2, 6, 2),
                Margin = new Padding(0, 0, 6, 4)
            };
            chip.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
            string prompt = chipText;
            chip.Click += (_, _) => SendPrompt(prompt);
            quickBar.Controls.Add(chip);
        }

        // 3. Input footer
        var inputBar = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            BackColor = Color.White,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(10, 8, 10, 10)
        };
        inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        inputBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        inputBar.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, inputBar.Width, 0);
        };

        txtInput = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F),
            MaxLength = 400,
            PlaceholderText = "Hỏi suất chiếu, SĐT hội viên, mã đơn...",
            Margin = new Padding(0, 3, 8, 0)
        };
        txtInput.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                SendPrompt(txtInput.Text);
            }
        };

        btnSend = UiTheme.PrimaryButton("Gửi");
        btnSend.Dock = DockStyle.Fill;
        btnSend.Margin = Padding.Empty;
        btnSend.Click += (_, _) => SendPrompt(txtInput.Text);

        inputBar.Controls.Add(txtInput, 0, 0);
        inputBar.Controls.Add(btnSend, 1, 0);

        // 4. Message feed
        feed = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = PanelBg,
            Padding = new Padding(10, 10, 10, 10)
        };
        feed.HorizontalScroll.Maximum = 0;
        feed.AutoScroll = false;
        feed.VerticalScroll.Visible = true;
        feed.AutoScroll = true;
        feed.SizeChanged += (_, _) => ResizeBubbles();

        // Dock order matters in WinForms: Fill first, then Top/Bottom
        Controls.Add(feed);
        Controls.Add(quickBar);
        Controls.Add(inputBar);
        Controls.Add(header);

        AddWelcomeMessage();
    }

    internal void FocusInput() => txtInput.Focus();

    private void WireDragHandle(Control handle)
    {
        handle.Cursor = Cursors.SizeAll;
        handle.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            dragStartScreen = Cursor.Position;
            dragStartLocation = Location;
            BringToFront();
        };
        handle.MouseMove += (_, _) =>
        {
            if (!dragging || Parent is null) return;
            Point cur = Cursor.Position;
            int dx = cur.X - dragStartScreen.X;
            int dy = cur.Y - dragStartScreen.Y;
            int maxLeft = Math.Max(0, Parent.ClientSize.Width - Width - 4);
            int maxTop = Math.Max(0, Parent.ClientSize.Height - Height - 4);
            Location = new Point(
                Math.Clamp(dragStartLocation.X + dx, 4, maxLeft),
                Math.Clamp(dragStartLocation.Y + dy, 4, maxTop));
            HasCustomPosition = true;
        };
        handle.MouseUp += (_, _) =>
        {
            dragging = false;
        };
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (resizingLeft || resizingTop)
        {
            if (Parent is null) return;
            Point current = Cursor.Position;
            int dx = current.X - resizeStartScreen.X;
            int dy = current.Y - resizeStartScreen.Y;

            int newLeft = resizeStartBounds.Left;
            int newTop = resizeStartBounds.Top;
            int newWidth = resizeStartBounds.Width;
            int newHeight = resizeStartBounds.Height;

            if (resizingLeft)
            {
                int maxW = Math.Max(MinimumSize.Width, resizeStartBounds.Right - 16);
                newWidth = Math.Clamp(resizeStartBounds.Width - dx, MinimumSize.Width, maxW);
                newLeft = resizeStartBounds.Right - newWidth;
            }

            if (resizingTop)
            {
                int maxH = Math.Max(MinimumSize.Height, resizeStartBounds.Bottom - 16);
                newHeight = Math.Clamp(resizeStartBounds.Height - dy, MinimumSize.Height, maxH);
                newTop = resizeStartBounds.Bottom - newHeight;
            }

            Bounds = new Rectangle(newLeft, newTop, newWidth, newHeight);
            HasCustomSize = true;
            return;
        }

        bool onLeft = e.X <= ResizeGrip;
        bool onTop = e.Y <= ResizeGrip;
        Cursor = onLeft && onTop ? Cursors.SizeNWSE
            : onLeft ? Cursors.SizeWE
            : onTop ? Cursors.SizeNS
            : Cursors.Default;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        bool onLeft = e.X <= ResizeGrip;
        bool onTop = e.Y <= ResizeGrip;
        if (onLeft || onTop)
        {
            resizingLeft = onLeft;
            resizingTop = onTop;
            resizeStartScreen = Cursor.Position;
            resizeStartBounds = Bounds;
            Capture = true;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (resizingLeft || resizingTop)
        {
            resizingLeft = false;
            resizingTop = false;
            Capture = false;
            UserResized?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!resizingLeft && !resizingTop)
            Cursor = Cursors.Default;
    }

    internal void SetBusy(bool isBusy)
    {
        busy = isBusy;
        txtInput.Enabled = !isBusy;
        btnSend.Enabled = !isBusy;
        btnSend.Text = isBusy ? "…" : "Gửi";
    }

    internal void AppendAssistantReply(PosAiChatResult result)
    {
        history.Add(new PosAiChatHistoryItem("assistant", result.Reply));
        if (history.Count > 12)
            history.RemoveRange(0, history.Count - 12);

        AddBotCard(result.Reply, result.PoweredBy, result.Actions, allowFeedback: true, userPrompt: lastUserPrompt);
        SetBusy(false);
        txtInput.Focus();
    }

    internal void AppendError(string errorMessage)
    {
        // Roll back the failed user turn from history so it doesn't pollute future AI context
        if (history.Count > 0 && history[^1].Role == "user")
            history.RemoveAt(history.Count - 1);

        AddBotCard(errorMessage, "Hệ thống", [], allowFeedback: false);
        SetBusy(false);
        txtInput.Focus();
    }

    private void ResetConversation()
    {
        if (busy) return;
        history.Clear();
        feed.SuspendLayout();
        while (feed.Controls.Count > 0)
        {
            var old = feed.Controls[0];
            feed.Controls.RemoveAt(0);
            old.Dispose();
        }
        feed.ResumeLayout();
        AddWelcomeMessage();
    }

    private void AddWelcomeMessage()
    {
        AddBotCard(
            "Chào đồng nghiệp! Mình là Bé Bắp POS. Bạn có thể hỏi nhanh suất chiếu sắp tới, doanh thu ca hiện tại, gửi SĐT hội viên hoặc mã đơn để mình tra và mở thẳng màn hình giúp nhé!",
            "Bé Bắp POS",
            [
                new PosAiActionDto("Mở Bán vé", "OpenTicketSales"),
                new PosAiActionDto("Mở Soát vé", "OpenCheckIn"),
                new PosAiActionDto("Quản lý ca", "OpenShifts")
            ]);
    }

    private void SendPrompt(string raw)
    {
        if (busy) return;
        string text = raw.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;

        txtInput.Text = string.Empty;
        lastUserPrompt = text;
        AddUserBubble(text);

        var snapshot = history.TakeLast(6).ToArray();
        history.Add(new PosAiChatHistoryItem("user", text));
        SetBusy(true);
        MessageSubmitted?.Invoke(text, snapshot);
    }

    private int BubbleContainerWidth =>
        Math.Max(220, feed.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 24);

    private void AddUserBubble(string text)
    {
        int maxWidth = BubbleContainerWidth;
        var wrap = new Panel
        {
            Width = maxWidth,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.Transparent
        };
        var bubble = new Label
        {
            Text = text,
            BackColor = UserBubbleBg,
            ForeColor = Color.White,
            Font = UiTheme.Body,
            AutoSize = true,
            MaximumSize = new Size(maxWidth - 40, 0),
            Padding = new Padding(10, 7, 10, 7)
        };
        wrap.Controls.Add(bubble);
        wrap.PerformLayout();
        bubble.Location = new Point(Math.Max(0, wrap.Width - bubble.PreferredWidth), 0);
        wrap.Height = bubble.PreferredHeight;

        feed.Controls.Add(wrap);
        ScrollToBottom();
    }

    private void AddBotCard(string text, string poweredBy, IReadOnlyList<PosAiActionDto> actions, bool allowFeedback = false, string? userPrompt = null)
    {
        int cardWidth = BubbleContainerWidth;
        var card = new Panel
        {
            Width = cardWidth,
            AutoSize = true,
            BackColor = BotBubbleBg,
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 0, 0, 10)
        };
        card.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, UiTheme.Border, ButtonBorderStyle.Solid);

        var stack = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Width = cardWidth - 20,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };

        var lblBody = new Label
        {
            Text = text,
            ForeColor = UiTheme.TextMain,
            Font = UiTheme.Body,
            AutoSize = true,
            MaximumSize = new Size(cardWidth - 24, 0),
            Margin = new Padding(0, 0, 0, 6)
        };
        stack.Controls.Add(lblBody);

        if (actions.Count > 0)
        {
            var actionFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(cardWidth - 24, 0),
                WrapContents = true,
                Margin = new Padding(0, 0, 0, 4),
                BackColor = Color.Transparent
            };
            foreach (var action in actions)
            {
                var btn = new Button
                {
                    Text = "↗ " + action.Label,
                    AutoSize = true,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(239, 246, 255),
                    ForeColor = UiTheme.Primary,
                    Font = new Font("Segoe UI", 8.2F, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Padding = new Padding(6, 2, 6, 2),
                    Margin = new Padding(0, 0, 6, 4)
                };
                btn.FlatAppearance.BorderColor = UiTheme.Primary;
                var captured = action;
                btn.Click += (_, _) => ActionClicked?.Invoke(captured);
                actionFlow.Controls.Add(btn);
            }
            stack.Controls.Add(actionFlow);
        }

        var footerRow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        footerRow.Controls.Add(new Label
        {
            Text = $"✨ {poweredBy}",
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Segoe UI", 7.8F, FontStyle.Italic),
            AutoSize = true,
            Margin = new Padding(0, 3, 8, 0)
        });

        if (allowFeedback)
        {
            var btnUp = CreateFeedbackButton("👍", "Hữu ích");
            var btnDown = CreateFeedbackButton("👎", "Chưa chính xác");
            var lblThanks = new Label
            {
                Text = string.Empty,
                ForeColor = UiTheme.Success,
                Font = new Font("Segoe UI", 7.8F, FontStyle.Regular),
                AutoSize = true,
                Margin = new Padding(4, 3, 0, 0),
                Visible = false
            };
            string capturedPrompt = userPrompt ?? string.Empty;
            string capturedReply = text;
            string capturedModel = poweredBy;

            async void HandleVote(bool helpful)
            {
                btnUp.Enabled = btnDown.Enabled = false;
                lblThanks.Text = "Đang gửi…";
                lblThanks.ForeColor = UiTheme.TextMuted;
                lblThanks.Visible = true;

                bool ok = true;
                if (FeedbackHandler is not null)
                    ok = await FeedbackHandler(helpful, capturedPrompt, capturedReply, capturedModel);

                if (IsDisposed) return;
                if (ok)
                {
                    (helpful ? btnUp : btnDown).BackColor = Color.FromArgb(219, 234, 254);
                    lblThanks.Text = helpful ? "Cảm ơn!" : "Đã ghi nhận";
                    lblThanks.ForeColor = helpful ? UiTheme.Success : UiTheme.TextMuted;
                }
                else
                {
                    btnUp.Enabled = btnDown.Enabled = true;
                    lblThanks.Text = "Chưa gửi được";
                    lblThanks.ForeColor = UiTheme.Danger;
                }
            }

            btnUp.Click += (_, _) => HandleVote(true);
            btnDown.Click += (_, _) => HandleVote(false);
            footerRow.Controls.Add(btnUp);
            footerRow.Controls.Add(btnDown);
            footerRow.Controls.Add(lblThanks);
        }

        stack.Controls.Add(footerRow);

        card.Controls.Add(stack);
        feed.Controls.Add(card);
        ScrollToBottom();
    }

    private void ResizeBubbles()
    {
        int cardWidth = BubbleContainerWidth;
        feed.SuspendLayout();
        try
        {
            foreach (Control c in feed.Controls)
            {
                c.Width = cardWidth;
                if (c.Controls.Count == 1 && c.Controls[0] is Label userBubble)
                {
                    userBubble.MaximumSize = new Size(Math.Max(140, cardWidth - 40), 0);
                    userBubble.Location = new Point(Math.Max(0, cardWidth - userBubble.PreferredWidth), 0);
                    c.Height = userBubble.PreferredHeight;
                }
                else if (c.Controls.Count == 1 && c.Controls[0] is FlowLayoutPanel stack)
                {
                    int innerW = Math.Max(160, cardWidth - 24);
                    stack.Width = cardWidth - 20;
                    foreach (Control child in stack.Controls)
                    {
                        if (child is Label lbl)
                            lbl.MaximumSize = new Size(innerW, 0);
                        else if (child is FlowLayoutPanel subFlow)
                            subFlow.MaximumSize = new Size(innerW, 0);
                    }
                }
            }
        }
        finally
        {
            feed.ResumeLayout(true);
        }
    }

    private void ScrollToBottom()
    {
        if (feed.Controls.Count > 0)
            feed.ScrollControlIntoView(feed.Controls[^1]);
    }

    private static Button CreateHeaderIconButton(string glyph, string tooltip)
    {
        var btn = new Button
        {
            Text = glyph,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(2, 4, 2, 4),
            AccessibleName = tooltip
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
        return btn;
    }

    private static Button CreateFeedbackButton(string glyph, string accessibleName)
    {
        var btn = new Button
        {
            Text = glyph,
            Size = new Size(26, 22),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Segoe UI Emoji", 8.5F, FontStyle.Regular),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 4, 0),
            Padding = Padding.Empty,
            AccessibleName = accessibleName
        };
        btn.FlatAppearance.BorderColor = UiTheme.Border;
        return btn;
    }
}
