using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using WW.Cad.Base;
using WW.Cad.Drawing;
using WW.Cad.Drawing.Wpf;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Cad.Model.Entities;
using WW.Cad.Model.Objects;
using WW.Drawing;
using WW.Math;

namespace WpfApplication {
    /// <summary>
    /// The main window renders the model.
    /// </summary>
    /// <remarks>
    /// This example uses classes WpfWireframeGraphics3DUsingDrawingVisual and WireframeGraphics2Cache.
    /// For model space the DrawingVisual objects are recreated from the cache when the window is resized or the canvas 
    /// RenderTransform changes. This is done because for model space line widths should remain the same regardless of 
    /// the zoom level. For paper space the line widths scale with the zoom level. 
    /// See also the documentation on <see cref="DxfEntity.LineWeight"/>.
    /// </remarks>
    public partial class MainWindow : Window {
        private DxfModel model;
        private DxfLayout paperSpaceLayout;
        private WpfWireframeGraphics3DUsingDrawingVisual wpfGraphics;
        private WpfWireframeGraphics3DUsingDrawingVisual.VisualContainer visualContainer;
        private WireframeGraphics2Cache graphicsCache;
        private GraphicsConfig graphicsConfig;
        private Bounds3D bounds;
        // The translation:
        // x = -1 is theleft side, x = 1 is the right side.
        // y = -1 is the bottom side, y = 1 is the top side.
        private Vector3D translation;
        private Vector3D translationAtMouseClick;
        private double scaling = 1d;
        private Point2D mouseDownLocation;
        private bool mouseDown;
        private Matrix4D centerTransform = Matrix4D.Identity;
        private Matrix4D projectionTransform;
        private RenderedEntityInfo highlightedEntity;
        private ArgbColor highlightColor = ArgbColors.Magenta;
        private ArgbColor secondaryHighlightColor = ArgbColors.Cyan;

        public event EventHandler<EntityEventArgs> EntitySelected;

        public MainWindow() {
            InitializeComponent();

            Init(App.FileName);
        }

        /// <summary>
        /// Reads a DXF model and creates 2D WPF graphics that are put onto the Canvas area.
        /// </summary>
        public void Init(string filename) {
            if (!string.IsNullOrEmpty(filename)) {
                string extension = System.IO.Path.GetExtension(filename);
                if (string.Compare(extension, ".dwg", true) == 0) {
                    model = DwgReader.Read(filename);
                } else {
                    model = DxfReader.Read(filename);
                }

                #region calculate the model's bounds to determine a proper dots per inch

                // The dots per inch value is important because it determines the eventual pen thickness.
                graphicsConfig = (GraphicsConfig)GraphicsConfig.AcadLikeWithWhiteBackground.Clone();
                BoundsCalculator boundsCalculator = new BoundsCalculator();
                if (model.ActiveLayout == null || model.Header.ShowModelSpace) {
                    boundsCalculator.GetBounds(model);
                } else {
                    paperSpaceLayout = model.ActiveLayout;
                    boundsCalculator.GetBounds(model, model.ActiveLayout);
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

                graphicsCache = new WireframeGraphics2Cache(false, true);
                graphicsCache.Config = graphicsConfig;
                if (paperSpaceLayout == null) {
                    // Center the drawables around (0, 0) to prevent floating point accuracy problems in case the drawing's
                    // center is far away from the origin.
                    centerTransform = Transformation4D.Translation(Point3D.Zero - bounds.Center);
                    graphicsCache.CreateDrawables(model, centerTransform);
                    bounds.Transform(centerTransform);
                } else {
                    graphicsCache.CreateDrawables(model, model.ActiveLayout);
                }

                wpfGraphics = new WpfWireframeGraphics3DUsingDrawingVisual();
                wpfGraphics.Config = graphicsConfig;
                wpfGraphics.EnableDrawablesUpdate();
                visualContainer = new WpfWireframeGraphics3DUsingDrawingVisual.VisualContainer();
                canvas.Children.Add(visualContainer);

                UpdateWpfGraphics();
                canvas.SizeChanged += canvas_SizeChanged;
            }
        }

        private void UpdateWpfGraphics() {
            wpfGraphics.Clear();
            IWireframeGraphicsFactory2 graphicsFactory = wpfGraphics.CreateGraphicsFactory(paperSpaceLayout);
            foreach (IWireframeDrawable2 drawable in graphicsCache.Drawables) {
                drawable.Draw(graphicsFactory);
            }
            UpdateWpfVisuals();
        }

        private void UpdateWpfVisuals() {
            visualContainer.Visuals.Clear();
            wpfGraphics.Draw(visualContainer.Visuals);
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
            // Select entity at mouse location if mouse didn't move
            if (model != null && mouseDown) {
                Point p = e.GetPosition(mainWindow);
                Point2D mouseUpLocation = new Point2D(p.X, p.Y);
                if (mouseUpLocation == mouseDownLocation) {
                    IList<RenderedEntityInfo> closestEntities;
                    const int testSquareWidth = 4;
                    if (model.ActiveLayout == null || model.Header.ShowModelSpace) {
                        closestEntities = EntitySelector.GetEntitiesCloseToPoint(model, graphicsConfig, projectionTransform * centerTransform, mouseDownLocation, testSquareWidth);
                    } else {
                        closestEntities = EntitySelector.GetEntitiesCloseToPoint(model, model.ActiveLayout, graphicsConfig, projectionTransform * centerTransform, mouseDownLocation, testSquareWidth);
                    }

                    // Unhighlight previously highlighted entity.
                    if (highlightedEntity != null) {
                        UnhighlightEntity(highlightedEntity);
                        highlightedEntity = null;
                    }
                    if (closestEntities.Count > 0) {
                        // Chose the last entity as it is drawn last, so will be on top.
                        highlightedEntity = closestEntities[closestEntities.Count - 1];
                        HighlightEntity(highlightedEntity);
                        DxfEntity entity = highlightedEntity.Entity;
                        OnEntitySelected(new EntityEventArgs(entity));
                    }

                    UpdateWpfVisuals();
                }
            }
            mouseDown = false;
            canvas.ReleaseMouseCapture();
        }

        private void UnhighlightEntity(RenderedEntityInfo entity) {
            IList<IWireframeDrawable2> drawables = graphicsCache.GetDrawables(entity);
            IWireframeGraphicsFactory2 graphicsFactory = null;
            wpfGraphics.UpdateDrawables(
                paperSpaceLayout,
                entity,
                () => {
                    foreach (IWireframeDrawable2 drawable in drawables) {
                        drawable.Draw(graphicsFactory);
                    }
                },
                o => graphicsFactory = o
            );
        }

        private void HighlightEntity(RenderedEntityInfo entity) {
            IList<IWireframeDrawable2> drawables = graphicsCache.GetDrawables(entity);
            WireframeGraphicsFactory2ColorChanger graphicsFactoryColorChanger = null;
            wpfGraphics.UpdateDrawables(
                paperSpaceLayout,
                entity,
                () => {
                    foreach (IWireframeDrawable2 drawable in drawables) {
                        drawable.Draw(graphicsFactoryColorChanger);
                    }
                },
                o => graphicsFactoryColorChanger = new WireframeGraphicsFactory2ColorChanger(o, ColorChanger)
            );
        }

        protected virtual void OnEntitySelected(EntityEventArgs e) {
            if (EntitySelected != null) {
                EntitySelected(this, e);
            }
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

            // Update the WPF graphics from the cache to fix the displayed line width (only needed for model space).
            if (model != null && (model.ActiveLayout == null || model.Header.ShowModelSpace)) {
                Vector3D delta = bounds.Delta;
                double scale = Math.Min(canvasWidth / delta.X, canvasHeight / delta.Y);
                graphicsConfig.DotsPerInch =
                    // Roughly the dots per inch value of the screen.
                    100d /
                    // Correction factor because the RenderTransform scales the stroke width.
                    scale;

                // In model space line weight is independent of zoom level, this again counters the scaling factor in RenderTransform.
                graphicsConfig.DotsPerInch /= scaling;

                UpdateWpfGraphics();
            }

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
            projectionTransform = 
                new Matrix4D(
                    transformGroup.Value.M11, transformGroup.Value.M12, 0, transformGroup.Value.OffsetX,
                    transformGroup.Value.M21, transformGroup.Value.M22, 0, transformGroup.Value.OffsetY,
                    0, 0, 1, 0,
                    0, 0, 0, 1
                );
        }

        private ArgbColor ColorChanger(ArgbColor argbColor) {
            ArgbColor result = highlightColor;
            if (argbColor == result) {
                result = secondaryHighlightColor;
            }
            return result;
        }
    }
}
