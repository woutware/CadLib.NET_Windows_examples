#region (C) Wout Ware 2005-2021
//
// File: Program.cs
//
// (c) 2005-2021 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

using WW;

namespace WinFormsViewExample {
    static class Program {
        [STAThread]
        public static void Main(string[] args) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            string filename = null;
            if (args.Length != 1) {
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Filter = "AutoCad files (*.dwg, *.dxf)|*.dxf;*.dwg";
                if (dialog.ShowDialog() == DialogResult.OK) {
                    filename = dialog.FileName;
                }
            } else {
                filename = args[0];
            }
            if (!string.IsNullOrEmpty(filename)) {
                Application.Run(new CadViewForm(filename));
            }
        }
    }
}
