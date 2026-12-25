namespace NSRetail.ReportForms.Stock.TransactionReports
{
    partial class ucClosureMode
    {
        private void InitializeComponent()
        {
            this.mode = new DevExpress.XtraEditors.RadioGroup();
            this.hint = new DevExpress.XtraEditors.LabelControl();
            ((System.ComponentModel.ISupportInitialize)(this.mode.Properties)).BeginInit();
            this.SuspendLayout();
            //
            // mode
            //
            this.mode.Dock = System.Windows.Forms.DockStyle.Left;
            this.mode.Name = "mode";
            this.mode.Properties.Columns = 2;
            this.mode.Properties.Items.AddRange(new DevExpress.XtraEditors.Controls.RadioGroupItem[] {
                new DevExpress.XtraEditors.Controls.RadioGroupItem(false, "Processed"),
                new DevExpress.XtraEditors.Controls.RadioGroupItem(true, "Running")});
            this.mode.EditValue = false;
            this.mode.Size = new System.Drawing.Size(348, 33);
            this.mode.TabIndex = 0;
            this.mode.EditValueChanged += new System.EventHandler(this.ModeChanged);
            //
            // hint
            //
            this.hint.Appearance.Options.UseTextOptions = true;
            this.hint.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            this.hint.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
            this.hint.Dock = System.Windows.Forms.DockStyle.Fill;
            this.hint.Name = "hint";
            this.hint.Padding = new System.Windows.Forms.Padding(12, 0, 0, 0);
            this.hint.TabIndex = 1;
            //
            // ucClosureMode
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
            this.Controls.Add(this.hint);
            this.Controls.Add(this.mode);
            this.Name = "ucClosureMode";
            this.Padding = new System.Windows.Forms.Padding(10, 3, 10, 0);
            this.Size = new System.Drawing.Size(1215, 36);
            ((System.ComponentModel.ISupportInitialize)(this.mode.Properties)).EndInit();
            this.ResumeLayout(false);
        }

        private DevExpress.XtraEditors.RadioGroup mode;
        private DevExpress.XtraEditors.LabelControl hint;
    }
}
