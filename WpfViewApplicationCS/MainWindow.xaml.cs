using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using WW.Cad.Base;
using WW.Cad.Drawing;
using WW.Cad.Drawing.Wpf;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Objects;
using WW.Math;

namespace WpfApplication {
    /// <summary>
    /// The main window renders the model.
    /// </summary>
    public partial class MainWindow : Window {
        private WpfWireframeGraphics3D wpfGraphics;
        private Bounds3D bounds;
        // The translation:
        // x = -1 is theleft side, x = 1 is the right side.
        // y = -1 is the bottom side, y = 1 is the top side.
        private Vector3D translation;
        private Vector3D translationAtMouseClick;
        private double scaling = 1d;
        private Point2D mouseDownLocation;
        private bool mouseDown;

        public MainWindow() {
            InitializeComponent();

            Init(App.FileName);
        }

        /// <summary>
        /// Reads a DXF model and creates 2D WPF graphics that are put onto the Canvas area.
        /// </summary>
        public void Init(string filename) {
            if (!string.IsNullOrEmpty(filename)) {
                DxfModel model;
                string extension = System.IO.Path.GetExtension(filename);
                if (string.Compare(extension, ".dwg", true) == 0) {
                    model = DwgReader.Read(filename);
                } else {
                    model = DxfReader.Read(filename);
                }

                DxfLayout paperSpaceLayout = model.ActiveLayout;
                if (model.Header.ShowModelSpace) {
                    paperSpaceLayout = null;
                }

                #region calculate the model's bounds to determine a proper dots per inch

                // The dots per inch value is important because it determines the eventual pen thickness.
                GraphicsConfig graphicsConfig = (GraphicsConfig)GraphicsConfig.AcadLikeWithWhiteBackground.Clone();
                BoundsCalculator boundsCalculator = new BoundsCalculator();
                if (paperSpaceLayout != null) {
                    boundsCalculator.GetBounds(model, paperSpaceLayout);
                } else {
                    boundsCalculator.GetBounds(model);
                }
                bounds = boundsCalculator.Bounds;
                Vector3D delta = bounds.Delta;
                Size estimatedCanvasSize = new Size(500d, 500d);
                double estimatedScale = Math.Min(estimatedCanvasSize.Width / delta.X, estimatedCanvasSize.Height / delta.Y);

                // For model space this corrects for the RenderTransform scaling of the stroke width (line width in model space is independent of scaling).
                // For paper space the RenderTransform should scale the stroke width, so don't adjust the DPI value.
                double penWidthCorrectionFactor = paperSpaceLayout == null ? estimatedScale : 1d;
                graphicsConfig.DotsPerInch =
                    // Roughly the dots per inch value of the screen.
                    100d /
                    penWidthCorrectionFactor;

                #endregion

                wpfGraphics = new WpfWireframeGraphics3D();
                wpfGraphics.Config = graphicsConfig;
                if (paperSpaceLayout != null) {
                    wpfGraphics.CreateDrawables(model, paperSpaceLayout);
                } else {
                    // Center the drawables around (0, 0) to prevent floating point accuracy problems in case the drawing's
                    // center is far away from the origin.
                    Matrix4D centerTransform = Transformation4D.Translation(Point3D.Zero - bounds.Center);
                    wpfGraphics.CreateDrawables(model, centerTransform);
                    bounds.Transform(centerTransform);
                }

                wpfGraphics.Draw(canvas.Children);

                canvas.SizeChanged += canvas_SizeChanged;
            }
        }

        /// <summary>
        /// Update the canvas RenderTransform.
        /// </summary>
        private void canvas_SizeChanged(object sender, SizeChangedEventArgs e) {
            UpdateRenderTransform();
        }

        private void Canvas_LeftButtonDown(object sender, MouseButtonEventArgs e) {
            mouseDown = true;
            translationAtMouseClick = translation;
            Point p = e.GetPosition(mainWindow);
            mouseDownLocation = new Point2D(p.X, p.Y);
            canvas.CaptureMouse();
        }

        /// <summary>
        /// Pan if the left mouse button is down.
        /// </summary>
        private void Canvas_MouseMove(object sender, MouseEventArgs e) {
            if (mouseDown) {
                Point p = e.GetPosition(mainWindow);
                Point2D mouseLocation = new Point2D(p.X, p.Y);
                Vector2D delta = mouseLocation - mouseDownLocation;
                translation =
                    translationAtMouseClick +
                        new Vector3D(
                            delta.X * 2d / canvas.ActualWidth,
                            -delta.Y * 2d / canvas.ActualHeight,
                            0d);
                UpdateRenderTransform();
            }
        }

        private void Canvas_LeftButtonUp(object sender, MouseButtonEventArgs e) {
            mouseDown = false;
            canvas.ReleaseMouseCapture();
        }

        /// <summary>
        /// Zoom in/out.
        /// </summary>
        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e) {
            int sign = Math.Sign(e.Delta);

            double newScaling = scaling;

            // wheel movement is forward 
            if (sign > 0) {
                newScaling *= 1.1d;
            }
            // wheel movement is backward 
            else if (sign < 0) {
                newScaling /= 1.1d;
            }
            Point p = e.GetPosition(mainWindow);

            // This is the post-zoom position.
            Point3D postZoomPosition =
                new Point3D(p.X / canvas.ActualWidth * 2d - 1d, -p.Y / canvas.ActualHeight * 2d + 1, 0d);

            // This is the pre-zoom position.
            Matrix4D zoomTranslation =
                Transformation4D.Translation((Vector3D)translation) *
                Transformation4D.Scaling(scaling);
            Point3D preZoomPosition = zoomTranslation.GetInverse().Transform(postZoomPosition);

            Matrix4D newZoomTranslation =
                Transformation4D.Translation((Vector3D)translation) *
                Transformation4D.Scaling(newScaling);
            Point3D uncorrectedPostZoomPosition = newZoomTranslation.Transform(preZoomPosition);

            translation += postZoomPosition - uncorrectedPostZoomPosition;
            scaling = newScaling;

            UpdateRenderTransform();
        }

        private void Canvas_LostMouseCapture(object sender, MouseEventArgs e) {
            mouseDown = false;
        }

        private void UpdateRenderTransform() {
            double canvasWidth = canvas.ActualWidth;
            double canvasHeight = canvas.ActualHeight;
            MatrixTransform baseTransform = DxfUtil.GetScaleWMMatrixTransform(
                (Point2D)bounds.Corner1,
                (Point2D)bounds.Corner2,
                (Point2D)bounds.Center,
                new Point2D(1d, canvasHeight),
                new Point2D(canvasWidth, 1d),
                new Point2D(0.5d * (canvasWidth + 1d), 0.5d * (canvasHeight + 1d))
                );

            TransformGroup transformGroup = new TransformGroup();
            transformGroup.Children.Add(baseTransform);
            transformGroup.Children.Add(new TranslateTransform() {
                X = -canvasWidth / 2d,
                Y = -canvasHeight / 2d
            });
            transformGroup.Children.Add(new ScaleTransform() {
                ScaleX = scaling,
                ScaleY = scaling
            });
            transformGroup.Children.Add(new TranslateTransform() {
                X = canvasWidth / 2d,
                Y = canvasHeight / 2d
            });
            transformGroup.Children.Add(new TranslateTransform() {
                X = translation.X * canvasWidth / 2d,
                Y = -translation.Y * canvasHeight / 2d
            });

            canvas.RenderTransform = transformGroup;
        }
    }
}
