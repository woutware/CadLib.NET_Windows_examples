#region (C) Wout Ware 2026
//
// File: Program.cs
//
// (c) 2026 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using WW.Cad.IO;
using WW.Cad.Model;

namespace DxfViewExample {
    static class Program {
        /// <summary>
        /// The main entry point for the application.
        /// Opens a DXF file and passes it to the MainForm.
        /// </summary>
        [STAThread]
        static void Main(string[] args) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string filename = null;
            if (args.Length > 0) {
                filename = args[0];
            } else {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "AutoCad files (*.dxf, *.dwg)|*.dxf;*.dwg";
                if (openFileDialog.ShowDialog() == DialogResult.OK) {
                    try {
                        filename = openFileDialog.FileName;
                    } catch (Exception ex) {
                        MessageBox.Show("Error occurred: " + ex.Message);
                        Environment.Exit(1);
                    }
                } else {
                    Environment.Exit(0);
                }
            }

            DxfModel model;
            string extension = Path.GetExtension(filename);
            if (string.Compare(extension, ".dwg", true) == 0) {
                model = DwgReader.Read(filename);
            } else {
                model = DxfReader.Read(filename);
            }
            Application.Run(new MainForm(model));
        }
    }
}
