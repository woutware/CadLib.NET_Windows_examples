# CadLib.NET for Windows example Visual Studio projects

This repository contains a number of basic C# and VB tutorials showing how to use CadLib.NET for Windows. [CadLib.NET is an industrial strength DWG and DXF read/write/display library with decades of history](https://www.woutware.com/cadlib-net).

Note that the CadLib.NET trial version is limited to only display the orange color.

[For the multi-platform version of CadLib, please visit the CadLib.NET_multi-platform_examples github repository, which contains multi-platform example projects and an Avalonia viewer example](https://github.com/woutware/CadLib.NET_multi-platform_examples).

The [CadLib.NET documentation with many examples can be found on the Wout Ware web site (needs registration to access)](https://www.woutware.com/doc/cadlib4.0/index.html). If you have any questions, please post your question on the [forum](https://www.woutware.com/forum).

## Getting a trial license

For these sample applications to work you will need a trial license.
The MyAppKeyPair.snk linked in the projects are not present in the repository,
you should generate your own strong name key and keep it private.

1. You can generate a strong name key with the following command in the Visual Studio command prompt:
    ```sn -k MyAppKeyPair.snk```

1. The next step is to extract the public key file from the strong name key (which is a key pair):
    ```sn -p MyAppKeyPair.snk MyAppPublicKey.snk```

1. Display the public key token for the public key: 	
    ```sn -t MyAppPublicKey.snk```

1. Go to the project properties Signing tab (or Build -> signing in VS2022), and check the "Sign the assembly" checkbox, 
   and choose the strong name key you created.

1. Register and get your trial license from [https://www.woutware.com/SoftwareLicenses](https://www.woutware.com/SoftwareLicenses).
   Enter your strong name key public key token that you got at step 3.


## Example projects overview

- [ExportExampleCS: a C# project showing how to export an AutoCAD drawing to various bitmap formats (jpg, png etc).](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/ExportExampleCS)
- [ExportExampleVB: a VB project showing how to export an AutoCAD drawing to various bitmap formats (jpg, png etc).](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/ExportExampleVB)
- [PdfExportExampleCS: a C# project showing how to export an AutoCAD drawing to a PDF file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/PdfExportExampleCS)
- [SvgExportExampleCS: a C# project showing how to export an AutoCAD drawing to a SVG file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/SvgExportExampleCS)
- [WinFormsExtendedViewExampleCS: A C# Windows Forms DWG and DXF file viewer with zoom and pan capabilities.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/WinFormsExtendedViewExampleCS)
- [WpfViewApplicationWithLineWidthCorrectionCS: A C# WPF DWG and DXF file viewer with zoom and pan capabilities.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/WpfViewApplicationWithLineWidthCorrectionCS)
- [WriteExampleCS: a C# project showing how to create a basic DWG or DXF file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/WriteExampleCS)
- [WriteExampleVB: a VB project showing how to create a basic DWG or DXF file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/WriteExampleVB)
- [GetCoordinatesCS: a basic C# project showing how to extract entity polyline geometry/coordinates from a DWG or DXF file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/GetCoordinatesCS)
- [GetCoordinatesVB: a basic C# project showing how to extract entity polyline geometry/coordinates from a DWG or DXF file.](https://github.com/woutware/CadLib.NET_Windows_examples/tree/main/GetCoordinatesVB)
