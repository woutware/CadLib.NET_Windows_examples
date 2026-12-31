using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing.Printing;
using System.Reflection;
using System.Text;

using WW.Cad.IO;
using WW.Cad.Model;

namespace WW.Cad.Examples {
    /// <summary>
    /// This program exports a single layout from a DWG or DXF file to an SVG file.
    /// </summary>
    class Program {
        static int Main(string[] args) {
            // For this application to work you will need a trial license.
            // Open File MyWWLicense.cs and follow the instructions on how to obtain and use a trial license.
            WW.MyWWLicense.Set();

            SvgExportOptions options = new SvgExportOptions();

            try {
                GetDefaultOptionsFromAppConfig(options);

                DxfModel model;
                if (!ParseArguments(args, options, out model)) {
                    ShowUsage();
                    return 1;
                }

                bool useLegacyExporter = false;
                if (useLegacyExporter) {
                    SvgExporterExample.ExportToSvg(model, options);
                } else {
                    // The V2 exporter is newer, but the classic exporter is more tried and true.
                    SvgExporterExampleV2.ExportToSvg(model, options);
                }
                Console.WriteLine($"File written to {options.OutputFilename}");
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                ShowUsage();
                return 1;
            }

            return 0;
        }

        private static void ShowUsage() {
            Console.WriteLine($"Usage: {Assembly.GetEntryAssembly().GetName().Name} [<options, see below>] <filename>");
            Console.WriteLine("Options:");
            Console.WriteLine("[-layoutname:<modelspace>|<layout name>]");
            Console.WriteLine("[-layoutindex:<layout index (model space at index 0)>]");
            Console.WriteLine("[-modelspaceorientation:<portrait|landscape|auto>]");
            Console.WriteLine("[-modelspacepaperkind:<paper kind (e.g. Letter, A4)>]");
            Console.WriteLine("[-output:<output filename>]");
            Console.WriteLine();
            Console.WriteLine("If the layout name or index is not specified, then the active layout is exported.");
            Console.WriteLine("If the output filename is not specified, the original filename is used, but with the .svg filename extension.");
        }

        private static void GetDefaultOptionsFromAppConfig(SvgExportOptions options) {
            var appSettings = ConfigurationManager.AppSettings;
            if (!string.IsNullOrEmpty(nameof(options.ModelSpacePaperKind))) {
                options.ModelSpacePaperKind = (PaperKind)Enum.Parse(typeof(PaperKind), appSettings[nameof(options.ModelSpacePaperKind)], true);
            }
            if (!string.IsNullOrEmpty(nameof(options.ModelSpaceOrientation))) {
                options.ModelSpaceOrientation = (PlotOrientation)Enum.Parse(typeof(PlotOrientation), appSettings[nameof(options.ModelSpaceOrientation)], true);
            }

            if (!string.IsNullOrEmpty(nameof(options.PaperSpaceDefaultPaperKind))) {
                options.PaperSpaceDefaultPaperKind = (PaperKind)Enum.Parse(typeof(PaperKind), appSettings[nameof(options.PaperSpaceDefaultPaperKind)], true);
            }
            if (!string.IsNullOrEmpty(nameof(options.PaperSpaceDefaultOrientation))) {
                options.PaperSpaceDefaultOrientation = (PlotOrientation)Enum.Parse(typeof(PlotOrientation), appSettings[nameof(options.PaperSpaceDefaultOrientation)], true);
            }
        }

        private static bool ParseArguments(string[] args, SvgExportOptions options, out DxfModel model) {
            if (args.Length < 1) {
                model = null;
                return false;
            }

            string filename = args[args.Length - 1];
            model = CadReader.Read(filename);

            for (int i = 0; i < args.Length - 1; ++i) {
                var arg = args[i];
                if (arg.StartsWith("-")) {
                    string option = arg.Substring(1);
                    int colonIndex = option.IndexOf(':');
                    if (colonIndex < 0) {
                        throw new ArgumentException($"Invalid option {option}");
                    }
                    string optionKey = option.Substring(0, colonIndex);
                    string optionValue = option.Substring(colonIndex + 1);
                    switch (optionKey) {
                        case "layoutindex":
                            int layoutIndex;
                            if (!int.TryParse(optionValue, out layoutIndex)) {
                                throw new ArgumentException($"Layout index {optionValue} is not a valid number.");
                            }
                            options.Layout = model.OrderedLayouts[layoutIndex];
                            break;
                        case "layoutname":
                            string layoutName = optionValue;
                            options.Layout = model.Layouts[layoutName];
                            break;
                        case "modelspaceorientation": {
                                PlotOrientation orientation;
                                if (!Enum.TryParse(optionValue, true, out orientation)) {
                                    throw new ArgumentException($"Invalid model space orientation {optionValue}");
                                }
                                options.ModelSpaceOrientation = orientation;
                                break;
                            }
                        case "modelspacepaperkind": {
                                PaperKind paperKind;
                                if (!Enum.TryParse(optionValue, true, out paperKind)) {
                                    throw new ArgumentException($"Invalid model space paper kind {optionValue}");
                                }
                                options.ModelSpacePaperKind = paperKind;
                                break;
                            }
                        case "output":
                            options.OutputFilename = optionValue;
                            break;
                        default:
                            throw new ArgumentException($"Invalid option {option}");
                    }
                } else {
                    throw new ArgumentException($"Invalid argument {args[i]}, must start with a '-' character.");
                }
            }
            return true;
        }
    }
}
