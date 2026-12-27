using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    partial class ImportFnBModal
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblSupplier;
        private System.Windows.Forms.ComboBox cboSupplier;
        private System.Windows.Forms.Label lblMode;
        private System.Windows.Forms.RadioButton rbExisting;
        private System.Windows.Forms.RadioButton rbNew;
        private System.Windows.Forms.Label lblItem;
        private System.Windows.Forms.ComboBox cboItem;
        private System.Windows.Forms.CheckBox chkShowAllProducts;
        private System.Windows.Forms.TextBox txtNewName;
        private System.Windows.Forms.ComboBox cboNewCategory;
        private System.Windows.Forms.Panel pnlNewDetails;
        private System.Windows.Forms.Label lblNewDescription;
        private System.Windows.Forms.TextBox txtNewDescription;
        private System.Windows.Forms.Label lblNewImageUrl;
        private System.Windows.Forms.TextBox txtNewImageUrl;
        private System.Windows.Forms.Label lblQty;
        private System.Windows.Forms.NumericUpDown numQty;
        private System.Windows.Forms.Label lblPrice;
        private System.Windows.Forms.NumericUpDown numPrice;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Button btnAddLine;
        private System.Windows.Forms.Button btnCancelEdit;
        private System.Windows.Forms.DataGridView gridLines;
        private System.Windows.Forms.Label lblLines;
        private System.Windows.Forms.Button btnEditLine;
        private System.Windows.Forms.Button btnRemoveLine;
        private System.Windows.Forms.Label lblNote;
        private System.Windows.Forms.TextBox txtNote;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnConfirm;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblSupplier = new Label();
            cboSupplier = new ComboBox();
            lblMode = new Label();
            rbExisting = new RadioButton();
            rbNew = new RadioButton();
            lblItem = new Label();
            cboItem = new ComboBox();
            chkShowAllProducts = new CheckBox();
            txtNewName = new TextBox();
            cboNewCategory = new ComboBox();
            pnlNewDetails = new Panel();
            lblNewDescription = new Label();
            txtNewDescription = new TextBox();
            lblNewImageUrl = new Label();
            txtNewImageUrl = new TextBox();
            lblQty = new Label();
            numQty = new NumericUpDown();
            lblPrice = new Label();
            numPrice = new NumericUpDown();
            lblTotal = new Label();
            btnAddLine = UiTheme.PrimaryButton("Thêm dòng");
            btnCancelEdit = UiTheme.SecondaryButton("Bỏ nhập");
            gridLines = new DataGridView();
            lblLines = new Label();
            btnEditLine = UiTheme.SecondaryButton("Sửa dòng");
            btnRemoveLine = UiTheme.SecondaryButton("Bỏ dòng");
            lblNote = new Label();
            txtNote = new TextBox();
            btnCancel = new Button();
            btnConfirm = new Button();
            ((System.ComponentModel.ISupportInitialize)numQty).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numPrice).BeginInit();
            pnlNewDetails.SuspendLayout();
            SuspendLayout();
            // 
            // lblSupplier
            // 
            lblSupplier.AutoSize = true;
            lblSupplier.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblSupplier.ForeColor = Color.FromArgb(15, 23, 42);
            lblSupplier.Location = new Point(20, 18);
            lblSupplier.Name = "lblSupplier";
            lblSupplier.Size = new Size(119, 23);
            lblSupplier.TabIndex = 20;
            lblSupplier.Text = "Nhà cung cấp";
            // 
            // cboSupplier
            // 
            cboSupplier.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSupplier.Location = new Point(20, 40);
            cboSupplier.Name = "cboSupplier";
            cboSupplier.Size = new Size(440, 29);
            cboSupplier.TabIndex = 1;
            // 
            // lblMode
            // 
            lblMode.AutoSize = true;
            lblMode.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblMode.ForeColor = Color.FromArgb(15, 23, 42);
            lblMode.Location = new Point(20, 76);
            lblMode.Name = "lblMode";
            lblMode.Size = new Size(111, 23);
            lblMode.TabIndex = 19;
            lblMode.Text = "Chế độ nhập";
            // 
            // rbExisting
            // 
            rbExisting.AutoSize = true;
            rbExisting.Checked = true;
            rbExisting.Location = new Point(20, 100);
            rbExisting.Name = "rbExisting";
            rbExisting.Size = new Size(223, 25);
            rbExisting.TabIndex = 3;
            rbExisting.TabStop = true;
            rbExisting.Text = "Chọn món trong danh mục ";
            rbExisting.UseVisualStyleBackColor = true;
            // 
            // rbNew
            // 
            rbNew.AutoSize = true;
            rbNew.Location = new Point(20, 126);
            rbNew.Name = "rbNew";
            rbNew.Size = new Size(406, 25);
            rbNew.TabIndex = 4;
            rbNew.Text = "Nhập món mới hoàn toàn";
            rbNew.UseVisualStyleBackColor = true;
            // 
            // lblItem
            // 
            lblItem.AutoSize = true;
            lblItem.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblItem.ForeColor = Color.FromArgb(15, 23, 42);
            lblItem.Location = new Point(20, 154);
            lblItem.Name = "lblItem";
            lblItem.Size = new Size(132, 21);
            lblItem.TabIndex = 18;
            lblItem.Text = "Chọn sản phẩm:";
            // 
            // cboItem
            // 
            cboItem.DropDownStyle = ComboBoxStyle.DropDownList;
            cboItem.Location = new Point(20, 174);
            cboItem.Name = "cboItem";
            cboItem.Size = new Size(440, 29);
            cboItem.TabIndex = 6;
            //
            // chkShowAllProducts
            //
            chkShowAllProducts.AutoSize = true;
            chkShowAllProducts.Location = new Point(304, 150);
            chkShowAllProducts.Name = "chkShowAllProducts";
            chkShowAllProducts.TabIndex = 5;
            chkShowAllProducts.Text = "Hiện tất cả món";
            chkShowAllProducts.UseVisualStyleBackColor = true;
            // 
            // txtNewName
            // 
            txtNewName.Location = new Point(20, 174);
            txtNewName.MaxLength = 160;
            txtNewName.Name = "txtNewName";
            txtNewName.PlaceholderText = "Tên món mới";
            txtNewName.Size = new Size(260, 29);
            txtNewName.TabIndex = 6;
            txtNewName.Visible = false;
            // 
            // cboNewCategory
            // 
            cboNewCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cboNewCategory.Location = new Point(290, 174);
            cboNewCategory.Name = "cboNewCategory";
            cboNewCategory.Size = new Size(170, 29);
            cboNewCategory.TabIndex = 7;
            //
            // pnlNewDetails
            //
            pnlNewDetails.Controls.Add(lblNewDescription);
            pnlNewDetails.Controls.Add(txtNewDescription);
            pnlNewDetails.Controls.Add(lblNewImageUrl);
            pnlNewDetails.Controls.Add(txtNewImageUrl);
            pnlNewDetails.Location = new Point(20, 207);
            pnlNewDetails.Name = "pnlNewDetails";
            pnlNewDetails.Size = new Size(440, 136);
            pnlNewDetails.TabIndex = 8;
            pnlNewDetails.Visible = false;
            //
            // lblNewDescription
            //
            lblNewDescription.AutoSize = true;
            lblNewDescription.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblNewDescription.Location = new Point(0, 4);
            lblNewDescription.Name = "lblNewDescription";
            lblNewDescription.Text = "Mô tả";
            //
            // txtNewDescription
            //
            txtNewDescription.Location = new Point(0, 26);
            txtNewDescription.MaxLength = 400;
            txtNewDescription.Multiline = true;
            txtNewDescription.Name = "txtNewDescription";
            txtNewDescription.ScrollBars = ScrollBars.Vertical;
            txtNewDescription.Size = new Size(436, 52);
            txtNewDescription.TabIndex = 1;
            //
            // lblNewImageUrl
            //
            lblNewImageUrl.AutoSize = true;
            lblNewImageUrl.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblNewImageUrl.Location = new Point(0, 82);
            lblNewImageUrl.Name = "lblNewImageUrl";
            lblNewImageUrl.Text = "Đường dẫn ảnh";
            //
            // txtNewImageUrl
            //
            txtNewImageUrl.Location = new Point(0, 104);
            txtNewImageUrl.MaxLength = 1000;
            txtNewImageUrl.Name = "txtNewImageUrl";
            txtNewImageUrl.PlaceholderText = "https://… hoặc /images/…";
            txtNewImageUrl.Size = new Size(436, 29);
            txtNewImageUrl.TabIndex = 2;
            cboNewCategory.Visible = false;
            // 
            // lblQty
            // 
            lblQty.AutoSize = true;
            lblQty.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblQty.ForeColor = Color.FromArgb(15, 23, 42);
            lblQty.Location = new Point(20, 214);
            lblQty.Name = "lblQty";
            lblQty.Size = new Size(128, 23);
            lblQty.TabIndex = 17;
            lblQty.Text = "Số lượng nhập";
            // 
            // numQty
            // 
            numQty.Location = new Point(20, 236);
            numQty.Maximum = 1_000_000;
            numQty.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numQty.Name = "numQty";
            numQty.Size = new Size(200, 29);
            numQty.TabIndex = 9;
            // 
            // lblPrice
            // 
            lblPrice.AutoSize = true;
            lblPrice.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblPrice.ForeColor = Color.FromArgb(15, 23, 42);
            lblPrice.Location = new Point(260, 214);
            lblPrice.Name = "lblPrice";
            lblPrice.Size = new Size(190, 23);
            lblPrice.TabIndex = 16;
            lblPrice.Text = "Đơn giá nhập sỉ (VNĐ)";
            // 
            // numPrice
            // 
            numPrice.Location = new Point(260, 236);
            numPrice.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            numPrice.Name = "numPrice";
            numPrice.Size = new Size(200, 29);
            numPrice.TabIndex = 11;
            numPrice.ThousandsSeparator = true;
            //
            // Line actions and receipt summary
            //
            btnAddLine.SetBounds(20, 280, 140, 36);
            btnAddLine.Name = "btnAddLine";
            btnAddLine.TabIndex = 12;
            btnCancelEdit.SetBounds(168, 280, 100, 36);
            btnCancelEdit.Name = "btnCancelEdit";
            btnCancelEdit.TabIndex = 13;
            lblLines.AutoSize = true;
            lblLines.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblLines.Location = new Point(486, 18);
            lblLines.Name = "lblLines";
            lblLines.Text = "Các món trong phiếu";
            gridLines.SetBounds(486, 44, 464, 318);
            gridLines.Name = "gridLines";
            gridLines.TabIndex = 14;
            btnEditLine.SetBounds(486, 372, 110, 34);
            btnEditLine.Name = "btnEditLine";
            btnEditLine.TabIndex = 15;
            btnRemoveLine.SetBounds(604, 372, 110, 34);
            btnRemoveLine.Name = "btnRemoveLine";
            btnRemoveLine.TabIndex = 16;
            lblNote.AutoSize = true;
            lblNote.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblNote.Location = new Point(486, 419);
            lblNote.Name = "lblNote";
            lblNote.Text = "Ghi chú chung cho phiếu";
            txtNote.SetBounds(486, 444, 464, 56);
            txtNote.Name = "txtNote";
            txtNote.Multiline = true;
            txtNote.ScrollBars = ScrollBars.Vertical;
            txtNote.TabIndex = 17;
            // 
            // lblTotal
            // 
            lblTotal.AutoSize = true;
            lblTotal.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblTotal.ForeColor = Color.FromArgb(15, 23, 42);
            lblTotal.Location = new Point(486, 513);
            lblTotal.Name = "lblTotal";
            lblTotal.Size = new Size(576, 30);
            lblTotal.TabIndex = 15;
            lblTotal.Text = "Tổng tiền phiếu: 0 đ";
            // 
            // btnCancel
            // 
            btnCancel.BackColor = Color.White;
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnCancel.ForeColor = Color.FromArgb(100, 116, 139);
            btnCancel.Location = new Point(720, 555);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(100, 36);
            btnCancel.TabIndex = 18;
            btnCancel.Text = "Hủy Bỏ";
            btnCancel.UseVisualStyleBackColor = false;
            // 
            // btnConfirm
            // 
            btnConfirm.BackColor = Color.FromArgb(37, 99, 235);
            btnConfirm.FlatAppearance.BorderSize = 0;
            btnConfirm.FlatStyle = FlatStyle.Flat;
            btnConfirm.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnConfirm.ForeColor = Color.White;
            btnConfirm.Location = new Point(830, 555);
            btnConfirm.Name = "btnConfirm";
            btnConfirm.Size = new Size(120, 36);
            btnConfirm.TabIndex = 19;
            btnConfirm.Text = "Xác Nhận";
            btnConfirm.UseVisualStyleBackColor = false;
            //
            // ImportFnBModal
            //
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(974, 613);
            Controls.Add(btnAddLine);
            Controls.Add(btnCancelEdit);
            Controls.Add(gridLines);
            Controls.Add(lblLines);
            Controls.Add(btnEditLine);
            Controls.Add(btnRemoveLine);
            Controls.Add(lblNote);
            Controls.Add(txtNote);
            Controls.Add(btnConfirm);
            Controls.Add(btnCancel);
            Controls.Add(lblTotal);
            Controls.Add(numPrice);
            Controls.Add(lblPrice);
            Controls.Add(numQty);
            Controls.Add(lblQty);
            Controls.Add(pnlNewDetails);
            Controls.Add(cboNewCategory);
            Controls.Add(txtNewName);
            Controls.Add(cboItem);
            Controls.Add(chkShowAllProducts);
            Controls.Add(lblItem);
            Controls.Add(rbNew);
            Controls.Add(rbExisting);
            Controls.Add(lblMode);
            Controls.Add(cboSupplier);
            Controls.Add(lblSupplier);
            Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "ImportFnBModal";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Tạo Phiếu Nhập Hàng";
            ((System.ComponentModel.ISupportInitialize)numQty).EndInit();
            ((System.ComponentModel.ISupportInitialize)numPrice).EndInit();
            pnlNewDetails.ResumeLayout(false);
            pnlNewDetails.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
