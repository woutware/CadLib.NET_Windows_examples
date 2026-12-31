using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using WW.Cad.Drawing.OpenGL;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Drawing;
using WW.Math;
using WW.OpenGL;
using WW.OpenGL.Win;

namespace OpenGLExample {
    /// <summary>
    /// The main form with a property grid on the left
    /// and a DXF view control on the right.
    /// </summary>
    public partial class MainForm : Form {
        public MainForm(DxfModel model) {
            InitializeComponent();

            viewControl.Model = model;
        }

        private void viewControl_EntitySelected(object sender, EntityEventArgs e) {
            propertyGrid.SelectedObject = e.Entity;
        }

        private void saveToBitmapToolStripMenuItem_Click(object sender, EventArgs e) {
            if (viewControl.Model == null) {
                MessageBox.Show("No drawing was loaded");
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "*.png (*.png)|*.png";
            DialogResult result = dialog.ShowDialog();
            if (result == DialogResult.OK) {
                IntPtr bitmapHandle;

                BitmapInfo bitmapInfo = new BitmapInfo();
                bitmapInfo.Size = 40;
                bitmapInfo.BitCount = (short)24;
                bitmapInfo.Planes = 1;
                bitmapInfo.Width = 500;
                bitmapInfo.Height = 500;

                PixelFormatDescriptor pfd = PixelFormatDescriptor.RGBA;
                pfd.Flags |= PFD.Flags.DrawToBitmap;
                pfd.ColorBits = 24;
                pfd.AlphaBits = 0;

                // This rendering context is passed to GLGraphics3D below, which will dispose it
                // at the end of the using block.
                RenderingContext bitmapRenderingContext =
                    RenderingContext.FromBitmapInfo(
                        bitmapInfo,
                        pfd,
                        out bitmapHandle
                    );
                using (GLGraphics3D glGraphics = new GLGraphics3D(bitmapRenderingContext)) {
                    GLUtil.InitGLGraphics(
                        glGraphics, 
                        viewControl.Model, 
                        viewControl.ModelBounds, 
                        new Size2D(bitmapInfo.Width, bitmapInfo.Height)
                    );
                    viewControl.SetTransformations(new Size2D(bitmapInfo.Width, bitmapInfo.Height), bitmapRenderingContext);
                    glGraphics.Paint(bitmapRenderingContext, bitmapInfo.Width, bitmapInfo.Height, false);
                }

                using (Bitmap bitmap = Bitmap.FromHbitmap(bitmapHandle)) {
                    Gdi32.DeleteObject(bitmapHandle);
                    bitmap.Save(dialog.FileName, ImageFormat.Png);
                }
            }
        }

        private void openToolStripMenuItem_Click(object sender, EventArgs e) {
            string filename = null;
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "AutoCAD files (*.dxf, *.dwg)|*.dxf;*.dwg";
            if (openFileDialog.ShowDialog() == DialogResult.OK) {
                try {
                    filename = openFileDialog.FileName;
                } catch (Exception ex) {
                    MessageBox.Show("Error occurred: " + ex.Message);
                    Environment.Exit(1);
                }

                DxfModel model;
                string extension = Path.GetExtension(filename);
                if (string.Compare(extension, ".dwg", true) == 0) {
                    model = DwgReader.Read(filename);
                } else {
                    model = DxfReader.Read(filename);
                }
                viewControl.Model = model;
            }
        }
    }
}
