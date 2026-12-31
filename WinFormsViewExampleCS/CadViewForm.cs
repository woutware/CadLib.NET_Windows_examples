#region (C) Wout Ware 2005-2007
//
// File: CadViewForm.cs
//
// (c) 2005-2007 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using WW.Actions;
using WW.Cad.Drawing;
using WW.Cad.Drawing.GDI;
using WW.Cad.Drawing.Wireframe;
using WW.Cad.Drawing.Wireframe.Gdi;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Objects;
using WW.Drawing;
using WW.Math;
using WW.Math.Geometry;

namespace WinFormsViewExample {
    /// <summary>
    /// A basic DWG/DXF viewer example without zooming/panning.
    /// For zooming and panning, see the WinFormsExtendedViewExampleCS example.
    /// </summary>
    public partial class CadViewForm : Form {
        private DxfModel model;
        private DxfLayout layout;
        private GraphicsConfig graphicsConfig;
#if USE_CLASSIC_RENDERING
        private GDIGraphics3D gdiGraphics3D;
#else
        private IDrawable drawableList = new DrawableList();
        private IDrawableInstance drawableInstance;
        private GdiDrawer drawer;
        private DrawableDrawContext drawContext;
#endif
        private Bounds3D bounds;
        private Matrix4D modelTransform = Matrix4D.Identity;
        // Transform from the (-1, -1) normalized coordinates to the Blinn clipper coordinate system (0, 1).
        private Matrix4D toBlinnCs = Transformation4D.Scaling(0.5d) * Transformation4D.Translation(1, 1, 0);
        private Matrix4D fromBlinnCs = Transformation4D.Translation(-1, -1, 0) * Transformation4D.Scaling(2d);
        private SimpleTransformationProvider3D transformationProvider;
        
        public CadViewForm(string filename) {
            //
            // The InitializeComponent() call is required for Windows Forms designer support.
            //
            InitializeComponent();

            // To prevent flicker.
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.DoubleBuffer, true);
            SetStyle(ControlStyles.UserPaint, true);
            
            BackColor = System.Drawing.Color.Black;
            graphicsConfig = new GraphicsConfig(BackColor) {
                RelativeShapeFlattenEpsilon = -0.05,
                ShapeFlattenEpsilon = 2
            };

            try {
                string extension = Path.GetExtension(filename);
                if (string.Compare(extension, ".dwg", true) == 0) {
                    model = DwgReader.Read(filename);
                } else {
                    model = DxfReader.Read(filename);
                }
            } catch (Exception e) {
                MessageBox.Show("Error occurred: " + e.Message);
                Environment.Exit(1);
            }

            bounds = new Bounds3D();

#if USE_CLASSIC_RENDERING
            gdiGraphics3D = new GDIGraphics3D(GraphicsConfig.AcadLikeWithBlackBackground);
            if (model.Header.ShowModelSpace || model.ActiveLayout == null || model.ActiveLayout == model.ModelLayout) {
                layout = model.ModelLayout;
                gdiGraphics3D.CreateDrawables(model);
            } else {
                layout = model.ActiveLayout;
                gdiGraphics3D.CreateDrawables(model, model.ActiveLayout, null);
            }

            gdiGraphics3D.BoundingBox(bounds, modelTransform);
#else
            DrawableStore drawableStore = new DrawableStore();
            if (model.Header.ShowModelSpace || model.ActiveLayout == null || model.ActiveLayout == model.ModelLayout) {
                layout = model.ModelLayout;
                drawableList = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, Matrix4D.Identity);
                CreateDrawContext();
                drawableList.GetWorldBounds(drawContext, bounds, false);
            } else {
                layout = model.ActiveLayout;
                drawableList = DrawableUtil.CreateDrawables(drawableStore, graphicsConfig, model, model.ActiveLayout);
                var plotAreaBounds = layout.GetPlotAreaBounds();
                CreateDrawContext();
                if (plotAreaBounds.Initialized) {
                    bounds.Update(plotAreaBounds);
                } else {
                    drawableList.GetWorldBounds(drawContext, bounds, false);
                }
            }

            drawableInstance = DrawableUtil.CreateDrawableInstance(drawContext, drawableList);
#endif

            transformationProvider = new SimpleTransformationProvider3D() {
                ModelBoundsFitType = ModelBoundsFitType.BoundsDiagonalXY
            };
            transformationProvider.TransformsChanged += new EventHandler(transformationProvider_TransformsChanged);
            transformationProvider.ResetTransforms(bounds);
            CalculateTo2DTransform();
        }

#if !USE_CLASSIC_RENDERING
        private void CreateDrawContext() {
            drawContext = new DrawableDrawContext(model, layout, graphicsConfig) {
                ClipSquare = new ClipSquare(),
                ShowDrawableBounds = false
            };
            drawContext.SetTransforms(Matrix4D.Identity, Matrix4D.Identity);
        }
#endif

        private Matrix4D CalculateTo2DTransform() {
            transformationProvider.ViewWindow = GetClientRectangle2D();
            Matrix4D to2DTransform = Matrix4D.Identity;
            if (model != null && bounds != null) {
                to2DTransform = transformationProvider.CompleteTransform;
            }

#if USE_CLASSIC_RENDERING
            gdiGraphics3D.To2DTransform = to2DTransform * modelTransform;
#endif
            return to2DTransform;
        }

        private Rectangle2D GetClientRectangle2D() {
            return new Rectangle2D(
                ClientRectangle.Left,
                ClientRectangle.Top,
                ClientRectangle.Right,
                ClientRectangle.Bottom
            );
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            // Be careful to check that the control was already initialized, 
            // in some cases the InitializeComponent call triggers an OnResize call.
            if (transformationProvider != null) {
                CalculateTo2DTransform();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
#if USE_CLASSIC_RENDERING
            gdiGraphics3D.Draw(e.Graphics, ClientRectangle);
#else
            Graphics gr = e.Graphics;
            gr.InterpolationMode = InterpolationMode.NearestNeighbor;

            if (drawContext == null) {
                CreateDrawContext();
            }

            drawContext.SetTransforms(
                toBlinnCs * transformationProvider.CanonicalProjectionTransform * transformationProvider.WorldTransform,
                transformationProvider.DecanonicalProjectionTransform * fromBlinnCs
            );

            drawer = new GdiDrawer(drawContext, gr);
            drawer.Graphics = gr;

            drawableInstance.Draw(drawContext, drawer, skipClipTest: false);
#endif
        }

        private void transformationProvider_TransformsChanged(object sender, EventArgs e) {
            CalculateTo2DTransform();
            Invalidate();
        }
    }
}