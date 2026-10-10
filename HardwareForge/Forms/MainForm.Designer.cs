namespace HardwareForge
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            SidebarPanel = new Panel();
            lblLogo = new Label();
            button1 = new Button();
            SidebarPanel.SuspendLayout();
            SuspendLayout();
            // 
            // SidebarPanel
            // 
            SidebarPanel.Controls.Add(button1);
            SidebarPanel.Controls.Add(lblLogo);
            SidebarPanel.Dock = DockStyle.Left;
            SidebarPanel.Location = new Point(0, 0);
            SidebarPanel.Name = "SidebarPanel";
            SidebarPanel.Size = new Size(300, 681);
            SidebarPanel.TabIndex = 0;
            // 
            // lblLogo
            // 
            lblLogo.AutoSize = true;
            lblLogo.Font = new Font("Segoe UI", 18F);
            lblLogo.Location = new Point(12, 9);
            lblLogo.Name = "lblLogo";
            lblLogo.Size = new Size(217, 32);
            lblLogo.TabIndex = 0;
            lblLogo.Text = "HARDWARE FORGE";
            // 
            // button1
            // 
            button1.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            button1.Location = new Point(0, 66);
            button1.Name = "button1";
            button1.Size = new Size(300, 59);
            button1.TabIndex = 1;
            button1.Text = "Home";
            button1.UseVisualStyleBackColor = true;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1264, 681);
            Controls.Add(SidebarPanel);
            Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Hardware Forge";
            WindowState = FormWindowState.Maximized;
            Load += Form1_Load;
            SidebarPanel.ResumeLayout(false);
            SidebarPanel.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel SidebarPanel;
        private Label lblLogo;
        private Button button1;
    }
}
