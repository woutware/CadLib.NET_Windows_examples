using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

using WW;

namespace WpfApplication {
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application {
        private static string filename;

        /// <summary>
        /// Gets the DXF file name if specified.
        /// </summary>
        public static string FileName {
            get { return filename; }
        }

        /// <summary>
        /// Lets the user choose a DXF file if not specified on the command line.
        /// </summary>
        private void Application_Startup(object sender, StartupEventArgs e) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            filename = null;
            if (e.Args.Length == 0) {
                OpenFileDialog dialog = new OpenFileDialog();
                dialog.Filter = "AutoCad files (*.DXF, *.DWG)|*.dxf;*.dwg";
                if (dialog.ShowDialog() == true) {
                    filename = dialog.FileName;
                }
            } else {
                filename = e.Args[0];
            }
        }
    }
}
