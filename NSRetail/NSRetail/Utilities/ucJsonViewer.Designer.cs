namespace NSRetail.Utilities
{
    partial class ucJsonViewer
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.tabMain = new DevExpress.XtraTab.XtraTabControl();
            this.tpTree = new DevExpress.XtraTab.XtraTabPage();
            this.tlJson = new DevExpress.XtraTreeList.TreeList();
            this.tlcKey = new DevExpress.XtraTreeList.Columns.TreeListColumn();
            this.tlcValue = new DevExpress.XtraTreeList.Columns.TreeListColumn();
            this.tpText = new DevExpress.XtraTab.XtraTabPage();
            this.txtJson = new DevExpress.XtraEditors.MemoEdit();
            ((System.ComponentModel.ISupportInitialize)(this.tabMain)).BeginInit();
            this.tabMain.SuspendLayout();
            this.tpTree.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.tlJson)).BeginInit();
            this.tpText.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtJson.Properties)).BeginInit();
            this.SuspendLayout();
            // 
            // tabMain
            // 
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Location = new System.Drawing.Point(0, 0);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedTabPage = this.tpTree;
            this.tabMain.Size = new System.Drawing.Size(500, 400);
            this.tabMain.TabIndex = 0;
            this.tabMain.TabPages.AddRange(new DevExpress.XtraTab.XtraTabPage[] {
            this.tpTree,
            this.tpText});
            // 
            // tpTree
            // 
            this.tpTree.Controls.Add(this.tlJson);
            this.tpTree.Name = "tpTree";
            this.tpTree.Size = new System.Drawing.Size(498, 370);
            this.tpTree.Text = "Tree";
            // 
            // tlJson
            // 
            this.tlJson.Columns.AddRange(new DevExpress.XtraTreeList.Columns.TreeListColumn[] {
            this.tlcKey,
            this.tlcValue});
            this.tlJson.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlJson.Location = new System.Drawing.Point(0, 0);
            this.tlJson.Name = "tlJson";
            this.tlJson.OptionsBehavior.Editable = false;
            this.tlJson.OptionsFind.AlwaysVisible = true;
            this.tlJson.Size = new System.Drawing.Size(498, 370);
            this.tlJson.TabIndex = 0;
            // 
            // tlcKey
            // 
            this.tlcKey.Caption = "Key";
            this.tlcKey.FieldName = "KEY";
            this.tlcKey.Name = "tlcKey";
            this.tlcKey.OptionsColumn.AllowSort = false;
            this.tlcKey.Visible = true;
            this.tlcKey.VisibleIndex = 0;
            this.tlcKey.Width = 200;
            // 
            // tlcValue
            // 
            this.tlcValue.Caption = "Value";
            this.tlcValue.FieldName = "VALUE";
            this.tlcValue.Name = "tlcValue";
            this.tlcValue.OptionsColumn.AllowSort = false;
            this.tlcValue.Visible = true;
            this.tlcValue.VisibleIndex = 1;
            this.tlcValue.Width = 280;
            // 
            // tpText
            // 
            this.tpText.Controls.Add(this.txtJson);
            this.tpText.Name = "tpText";
            this.tpText.Size = new System.Drawing.Size(498, 370);
            this.tpText.Text = "Text";
            // 
            // txtJson
            // 
            this.txtJson.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtJson.Location = new System.Drawing.Point(0, 0);
            this.txtJson.Name = "txtJson";
            this.txtJson.Properties.Appearance.Font = new System.Drawing.Font("Consolas", 10F);
            this.txtJson.Properties.Appearance.Options.UseFont = true;
            this.txtJson.Properties.ReadOnly = true;
            this.txtJson.Properties.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txtJson.Properties.WordWrap = false;
            this.txtJson.Size = new System.Drawing.Size(498, 370);
            this.txtJson.TabIndex = 0;
            // 
            // ucJsonViewer
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.tabMain);
            this.Name = "ucJsonViewer";
            this.Size = new System.Drawing.Size(500, 400);
            ((System.ComponentModel.ISupportInitialize)(this.tabMain)).EndInit();
            this.tabMain.ResumeLayout(false);
            this.tpTree.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.tlJson)).EndInit();
            this.tpText.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.txtJson.Properties)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private DevExpress.XtraTab.XtraTabControl tabMain;
        private DevExpress.XtraTab.XtraTabPage tpTree;
        private DevExpress.XtraTab.XtraTabPage tpText;
        private DevExpress.XtraTreeList.TreeList tlJson;
        private DevExpress.XtraTreeList.Columns.TreeListColumn tlcKey;
        private DevExpress.XtraTreeList.Columns.TreeListColumn tlcValue;
        private DevExpress.XtraEditors.MemoEdit txtJson;
    }
}
