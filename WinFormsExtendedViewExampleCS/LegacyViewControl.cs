#region (C) Wout Ware 2026
//
// File: LegacyViewControl.cs
//
// (c) 2026 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WinFormsViewExample;
using WW.Actions;
using WW.Cad.Actions;
using WW.Cad.Drawing;
using WW.Cad.Drawing.GDI;
using WW.Cad.Model;
using WW.Cad.Model.Objects;
using WW.Drawing;
using WW.Math;
using WW.Math.Geometry;
using WW.Windows;

namespace DxfViewExample {
    /// <summary>
    /// This is a control that shows a <see cref="DxfModel"/> using the legacy <see cref="WW.Cad.Drawing.GDI.GDIGraphics3D"/>
    /// rendering pipeline. This control has been replaced by <see cref="ViewControl"/>.
    /// Clicking with the middle/right mouse button and dragging with the mouse pans the drawing.
    /// Clicking with the left mouse button (and optionally dragging) selects one or more entities and
    /// shows the selection in the property grid.
    /// Using the scroll wheel zooms in on the mouse position.
    /// </summary>
    public partial class LegacyViewControl : UserControl {
        private DxfModel model;
        private GraphicsConfig graphicsConfig;
        private GDIGraphics3D gdiGraphics3D;
        private WireframeGraphicsCache graphicsCache;
        private GraphicsHelper graphicsHelper;
        private Bounds3D bounds;
        private Matrix4D from2DTransform;
        private IList<RenderedEntityInfo> highlightedEntities;
        private ArgbColor highlightColor = ArgbColors.Magenta;
        private ArgbColor secondaryHighlightColor = ArgbColors.Cyan;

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

        public LegacyViewControl() {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.DoubleBuffer, true);
            SetStyle(ControlStyles.UserPaint, true);

            graphicsConfig = new GraphicsConfig(BackColor);

            graphicsCache = new WireframeGraphicsCache(false, true);
            graphicsCache.Config = graphicsConfig;

            graphicsHelper = new GraphicsHelper(System.Drawing.Color.Blue);

            bounds = new Bounds3D();

            transformationProvider = new SimpleTransformationProvider3D();
            transformationProvider.TransformsChanged += new EventHandler(transformationProvider_TransformsChanged);
            panInteractor = new SimplePanInteractor(transformationProvider);
            rotateInteractor = new SimpleRotateInteractor(transformationProvider);
            rotateInteractorDrawable = new SimpleRotateInteractor.WinFormsDrawable(rotateInteractor);
            rectZoomInteractor = new SimpleRectZoomInteractor(transformationProvider);
            zoomWheelInteractor = new SimpleZoomWheelInteractor(transformationProvider);
            rectZoomInteractorDrawable = new SimpleRectZoomInteractor.WinFormsDrawable(rectZoomInteractor);
            commandInvoker = new CommandInvoker();
            selectInteractor = new SelectInteractor(graphicsCache, graphicsConfig, commandInvoker);
            selectInteractorDrawable = new SelectInteractor.WinFormsDrawable(selectInteractor);
            selectInteractor.SelectionChanged += SelectInteractor_SelectionChanged;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DxfModel Model {
            get { 
                return model; 
            }
            set { 
                model = value;
                if (model != null) {
                    DxfLayout layout = null;
                    if (model.Header.ShowModelSpace || model.ActiveLayout == null || model.ActiveLayout == model.ModelLayout) {
                        graphicsCache.CreateDrawables(model);
                    } else {
                        layout = model.ActiveLayout;
                        graphicsCache.CreateDrawables(model, model.ActiveLayout);
                    }
                    bounds.Reset();

                    gdiGraphics3D = new GDIGraphics3D(graphicsConfig);
                    gdiGraphics3D.EnableDrawablesUpdate();

                    graphicsCache.Draw(gdiGraphics3D.CreateGraphicsFactory());
                    gdiGraphics3D.BoundingBox(bounds, Matrix4D.Identity);

                    // Set layout to get correct line width in paper space layouts.
                    gdiGraphics3D.Layout = layout != null && layout.PaperSpace ? layout : null;
                    transformationProvider.ResetTransforms(bounds);
                    // Uncomment for rotation example.
                    //transformationProvider.ModelOrientation = QuaternionD.FromAxisAngle(Vector3D.ZAxis, 30d * Math.PI / 180d);
                    selectInteractor.SetLayout(model, null, model.Entities);

                    CalculateTo2DTransform();
                    Invalidate();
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
            if (gdiGraphics3D != null) {
                gdiGraphics3D.Draw(e.Graphics, ClientRectangle);
                InteractionContext context =
                    new InteractionContext(
                        GetClientRectangle2D(),
                        transformationProvider.CompleteTransform,
                        true,
                        new ArgbColor(BackColor.ToArgb())
                    );
                if (currentInteractorDrawable != null && currentInteractorDrawable != selectInteractorDrawable) {
                    currentInteractorDrawable.Draw(e, graphicsHelper, context);
                }
                selectInteractorDrawable.Draw(e, graphicsHelper, context);
            }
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

            if (activeInteractor != null) {
                activeInteractor.ProcessMouseButtonUp(new CanonicalMouseEventArgs(e), GetInteractionContext());
                activeInteractor.Deactivate();
                activeInteractor = null;
                Invalidate();
            }
            currentInteractorDrawable = null;
        }

        private void SelectInteractor_SelectionChanged(object sender, EventArgs e) {
            IList<RenderedEntityInfo> selectedEntities = selectInteractor.SelectedEntities;
            if (highlightedEntities != null) {
                foreach (var entity in highlightedEntities) {
                    UnhighlightEntity(entity);
                }
                Invalidate();
                highlightedEntities = null;
            }
            if (selectedEntities.Count > 0) {
                highlightedEntities = new List<RenderedEntityInfo>(selectedEntities);
                // Chose the last entity as it is drawn last, so will be on top.
                foreach (var entity in highlightedEntities) {
                    HighlightEntity(entity);
                }
                OnEntitySelectionChanged(new EventArgs());
                Invalidate();
            }
        }

        private void UnhighlightEntity(RenderedEntityInfo entity) {
            IList<IWireframeDrawable> drawables = graphicsCache.GetDrawables(entity);
            IWireframeGraphicsFactory graphicsFactory = null;
            gdiGraphics3D.UpdateDrawables(
                entity,
                () => {
                    foreach (IWireframeDrawable drawable in drawables) {
                        drawable.Draw(graphicsFactory);
                    }
                },
                o => graphicsFactory = o
            );
        }

        private void HighlightEntity(RenderedEntityInfo entity) {
            IList<IWireframeDrawable> drawables = graphicsCache.GetDrawables(entity);
            WireframeGraphicsFactoryColorChanger graphicsFactoryColorChanger = null;
            gdiGraphics3D.UpdateDrawables(
                entity,
                () => {
                    foreach (IWireframeDrawable drawable in drawables) {
                        drawable.Draw(graphicsFactoryColorChanger);
                    }
                },
                o => graphicsFactoryColorChanger = new WireframeGraphicsFactoryColorChanger(o, ColorChanger)
            );
        }

        protected override void OnMouseWheel(MouseEventArgs e) {
            base.OnMouseWheel(e);

            zoomWheelInteractor.Activate();
            zoomWheelInteractor.ProcessMouseWheel(new CanonicalMouseEventArgs(e), GetInteractionContext());
            zoomWheelInteractor.Deactivate();

            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            System.Windows.Input.Key key;
            System.Windows.Input.ModifierKeys modifierKeys;
            InputUtil.GetWindowsKey(keyData, out key, out modifierKeys);
            IInteractor interactor = new ShowPositionInteractor();
            Point p = PointToClient(MousePosition);
            bool handled = interactor.ProcessKeyDown(
                new CanonicalMouseEventArgs(new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, 0)),
                key,
                modifierKeys,
                GetInteractionContext()
            );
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
            if (gdiGraphics3D != null) {
                gdiGraphics3D.To2DTransform = to2DTransform;
            }
            from2DTransform = to2DTransform.GetInverse();
            selectInteractor.ProjectionTransform = to2DTransform;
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

        private ArgbColor ColorChanger(ArgbColor argbColor) {
            ArgbColor result = highlightColor;
            if (argbColor == result) {
                result = secondaryHighlightColor;
            }
            return result;
        }
    }
}
