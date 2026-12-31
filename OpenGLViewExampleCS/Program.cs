using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace WW.Examples {
    static class Program {
        [STAThread]
        public static void Main(string[] args) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            string filename = null;
            if (args.Length > 0) {
                filename = args[0];
            } else {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "AutoCad files (*.dwg, *.dxf)|*.dxf;*.dwg";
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
            Application.Run(new OpenGLViewExample(filename));
        }
    }
}
