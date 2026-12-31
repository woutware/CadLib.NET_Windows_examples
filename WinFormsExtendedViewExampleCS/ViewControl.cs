#region (C) Wout Ware 2026
//
// File: ViewControl.cs
//
// (c) 2026 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using WW.Actions;
using WW.Cad.Actions;
using WW.Cad.Drawing;
using WW.Cad.Drawing.Wireframe;
using WW.Cad.Drawing.Wireframe.Gdi;
using WW.Cad.Model;
using WW.Cad.Model.Objects;
using WW.Drawing;
using WW.Math;
using WW.Math.Geometry;

namespace DxfViewExample {
    /// <summary>
    /// This is a control that shows a DxfModel.
    /// Clicking with the middle/right mouse button and dragging with the mouse pans the drawing.
    /// Clicking with the left mouse button (and optionally dragging) selects one or more entities and
    /// shows the selection in the property grid.
    /// Using the scroll wheel zooms in on the mouse position.
    /// </summary>
    /// <remarks>
    /// This control uses the <see cref="GdiDrawer"/> to render that replaces the legacy <see cref="WW.Cad.Drawing.GDI.GDIGraphics3D"/> renderer.
    /// For the legacy rendering pipeline that uses <see cref="WW.Cad.Drawing.GDI.GDIGraphics3D"/>, see the <see cref="LegacyViewControl"/>.
    /// </remarks>
    public partial class ViewControl : UserControl {
        private DxfModel model;
        private DxfLayout layout;
        private IDrawable drawableList = new DrawableList();
        private IDrawableInstance drawableInstance;
        private GdiDrawer drawer;
        private GraphicsConfig graphicsConfig;
        private GraphicsHelper graphicsHelper;
        private Bounds3D bounds;

        private DrawableDrawContext drawContext;
        private Matrix4D from2DTransform;
        // Transform from the (-1, -1) normalized coordinates to the Blinn clipper coordinate system (0, 1).
        private Matrix4D toBlinnCs = Transformation4D.Scaling(0.5d) * Transformation4D.Translation(1, 1, 0);
        private Matrix4D fromBlinnCs = Transformation4D.Translation(-1, -1, 0) * Transformation4D.Scaling(2d);

        #region selection, zooming and panning
        private CommandInvoker commandInvoker;
        private SimpleTransformationProvider3D transformationProvider;

        private Interactor activeInteractor;
        private IInteractorWinFormsDrawable currentInteractorDrawable;

        private SimplePanInteractor panInteractor;
        private SimpleRotateInteractor rotateInteractor;
        private IInteractorWinFormsDrawable rotateInteractorDrawable;
        private SimpleRectZoomInteractor rectZoomInteractor;
        private SimpleZoomWheelInteractor zoomWheelInteractor;
        private IInteractorWinFormsDrawable rectZoomInteractorDrawable;
        private SelectInteractor selectInteractor;
        private IInteractorWinFormsDrawable selectInteractorDrawable;
        #endregion

        public event EventHandler<EventArgs> EntitySelectionChanged;

        public ViewControl() {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.DoubleBuffer, true);
            SetStyle(ControlStyles.UserPaint, true);

            graphicsConfig = new GraphicsConfig(BackColor) {
                RelativeShapeFlattenEpsilon = -0.05,
                ShapeFlattenEpsilon = 2,
                HatchOverflowHandling = HatchOverflowHandling.Discard
            };
            graphicsHelper = new GraphicsHelper(System.Drawing.Color.Blue);
            bounds = new Bounds3D();

            transformationProvider = new SimpleTransformationProvider3D() {
                ModelBoundsFitType = ModelBoundsFitType.BoundsDiagonalXY
            };
            transformationProvider.TransformsChanged += new EventHandler(transformationProvider_TransformsChanged);

            panInteractor = new SimplePanInteractor(transformationProvider);
            rotateInteractor = new SimpleRotateInteractor(transformationProvider);
            rotateInteractorDrawable = new SimpleRotateInteractor.WinFormsDrawable(rotateInteractor);
            rectZoomInteractor = new SimpleRectZoomInteractor(transformationProvider);
            zoomWheelInteractor = new SimpleZoomWheelInteractor(transformationProvider);
            rectZoomInteractorDrawable = new SimpleRectZoomInteractor.WinFormsDrawable(rectZoomInteractor);
            commandInvoker = new CommandInvoker();
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DxfModel Model {
            get { 
                return model; 
            }
            set { 
                model = value;
                if (model != null) {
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

                    transformationProvider.ResetTransforms(bounds);
                    // Uncomment for rotation example.
                    //transformationProvider.ModelOrientation = QuaternionD.FromAxisAngle(Vector3D.ZAxis, 30d * Math.PI / 180d);
                    //selectInteractor.SetLayout(model, null, model.Entities);

                    CalculateTo2DTransform();
                    Invalidate();

                    var entitySelection = new EntitySelection(drawContext, drawableInstance, (o) => o.Bitmap);
                    selectInteractor = new SelectInteractor(entitySelection, drawContext.Config, commandInvoker);
                    selectInteractorDrawable = new SelectInteractor.WinFormsDrawable(selectInteractor);
                    selectInteractor.SelectionChanged += SelectInteractor_SelectionChanged;
                }
            }
        }

        public IList<RenderedEntityInfo> SelectedEntities {
            get { return selectInteractor.SelectedEntities; }
        }

        public Point2D GetModelSpaceCoordinates(Point2D screenSpaceCoordinates) {
            return from2DTransform.TransformTo2D(screenSpaceCoordinates);
        }

        protected override void OnPaint(PaintEventArgs e) {
            if (layout != null) {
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

                InteractionContext context =
                    new InteractionContext(
                        GetClientRectangle2D(),
                        transformationProvider.CompleteTransform,
                        true,
                        new ArgbColor(BackColor.ToArgb())
                    );
                if (currentInteractorDrawable != null) {
                    currentInteractorDrawable.Draw(e, graphicsHelper, context);
                }
            }
        }

        private void CreateDrawContext() {
            drawContext = new DrawableDrawContext(model, layout, graphicsConfig) {
                ClipSquare = new ClipSquare(),
                ShowDrawableBounds = false
            };
            drawContext.SetTransforms(Matrix4D.Identity, Matrix4D.Identity);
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

        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            activeInteractor = null;
            currentInteractorDrawable = null;

            if (ModifierKeys == Keys.Shift) {
                activeInteractor = rectZoomInteractor;
                currentInteractorDrawable = rectZoomInteractorDrawable;
            } else if (e.Button == MouseButtons.Left) {
                activeInteractor = selectInteractor;
                currentInteractorDrawable = selectInteractorDrawable;
            } else if (e.Button == MouseButtons.Right) {
                activeInteractor = rotateInteractor;
                currentInteractorDrawable = rotateInteractorDrawable;
            } else {
                activeInteractor = panInteractor;
            }
            if (activeInteractor != null) {
                activeInteractor.Activate();
                activeInteractor.ProcessMouseButtonDown(new CanonicalMouseEventArgs(e), GetInteractionContext());
            }
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if (activeInteractor != null) {
                activeInteractor.ProcessMouseMove(new CanonicalMouseEventArgs(e), GetInteractionContext());
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);

            if (drawContext != null) {
                if (activeInteractor != null) {
                    activeInteractor.ProcessMouseButtonUp(new CanonicalMouseEventArgs(e), GetInteractionContext());
                    activeInteractor.Deactivate();
                    activeInteractor = null;
                    Invalidate();
                }
                currentInteractorDrawable = null;
            }
        }

        private void SelectInteractor_SelectionChanged(object sender, EventArgs e) {
            OnEntitySelectionChanged(e);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e) {
            base.OnMouseWheel(e);

            zoomWheelInteractor.Activate();
            zoomWheelInteractor.ProcessMouseWheel(new CanonicalMouseEventArgs(e), GetInteractionContext());
            zoomWheelInteractor.Deactivate();

            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            //System.Windows.Input.Key key;
            //System.Windows.Input.ModifierKeys modifierKeys;
            //InputUtil.GetWindowsKey(keyData, out key, out modifierKeys);
            //IInteractor interactor = new ShowPositionInteractor();
            //Point p = PointToClient(MousePosition);
            //bool handled = interactor.ProcessKeyDown(
            //    new CanonicalMouseEventArgs(new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, 0)),
            //    key,
            //    modifierKeys,
            //    GetInteractionContext()
            //);
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected virtual void OnEntitySelectionChanged(EventArgs e) {
            if (EntitySelectionChanged != null) {
                EntitySelectionChanged(this, e);
            }
        }

        private Matrix4D CalculateTo2DTransform() {
            transformationProvider.ViewWindow = GetClientRectangle2D();
            Matrix4D to2DTransform = Matrix4D.Identity;
            if (model != null && bounds != null) {
                to2DTransform = transformationProvider.CompleteTransform;
            }
            from2DTransform = to2DTransform.GetInverse();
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

        private void transformationProvider_TransformsChanged(object sender, EventArgs e) {
            CalculateTo2DTransform();
            Invalidate();
        }

        private InteractionContext GetInteractionContext() {
            return new InteractionContext(
                new Rectangle2D(ClientRectangle.Left, ClientRectangle.Top, ClientRectangle.Right, ClientRectangle.Bottom), 
                transformationProvider.CompleteTransform, 
                true,
                BackColor
            );
        }
    }
}
