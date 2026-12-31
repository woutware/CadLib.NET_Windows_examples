using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;

using WW.Actions;
using WW.Cad.Drawing;
using WW.Cad.Drawing.OpenGL;
using WW.Cad.Model;
using WW.Cad.Model.Entities;
using WW.ComponentModel;
using WW.Drawing;
using WW.Math;
using WW.Math.Geometry;
using WW.OpenGL;
using WW.OpenGL.Actions;
using WW.OpenGL.Win;

namespace OpenGLExample {
    /// <summary>
    /// This is a control that shows a DxfModel.
    /// Dragging with the mouse pans the drawing.
    /// Clicking on the drawing selects the closest entity and
    /// shows it in the property grid.
    /// Using the scroll wheel zooms in on the mouse position.
    /// </summary>
    public partial class ViewControl : UserControl {
        private DxfModel model;
        private RenderMode renderMode = RenderMode.Normal;
        private GLGraphics3D glGraphics;
        // For regular rendering this can be omitted, this is used for hidden wireframe rendering.
        private GLGraphics3D glGraphicsEraseFaces;
        private Bounds3D bounds;
        private Point mouseClickLocation;
        private bool shiftPressed;
        private Matrix4D modelViewTransform;
        private Matrix4D canonicalProjectionTransform;
        private Matrix4D projectionTransform;
        private bool updatingTransforms;
        private bool handleCreated; // Can't do OpenGL calls before handle is created.

        #region zooming, rotating and panning
        private SimpleTransformationProvider3D transformationProvider;
        private SimplePanInteractor panInteractor;
        private SimpleRotateInteractor rotateInteractor;
        private SimpleRectZoomInteractor rectZoomInteractor;
        private SimpleZoomWheelInteractor zoomWheelInteractor;
        private IInteractorGLDrawable rectZoomInteractorDrawable;
        private IInteractorGLDrawable currentInteractorDrawable;
        private IInteractor currentInteractor;
        #endregion

        public event EventHandler<EntityEventArgs> EntitySelected;

        public ViewControl() {
            InitializeComponent();

            //BackColor = System.Drawing.Color.White;

            glGraphics = new GLGraphics3D();
            glGraphics.GraphicsConfig = (GraphicsConfig)GraphicsConfig.AcadLikeWithBlackBackground.Clone();
            bounds = new Bounds3D();
            glGraphics.GraphicsConfig.BackColor = BackColor;
            glGraphics.GraphicsConfig.ShapeFlattenEpsilon = -0.1d;
            glGraphics.BeforeDrawScene += GlGraphicsOnBeforeDrawScene;
            glGraphics.AfterDrawScene += GlGraphicsOnAfterDrawScene;
            if (renderMode == RenderMode.HiddenWireframe || renderMode == RenderMode.Wireframe) {
                glGraphics.TextPolygonMode = PolygonMode.Fill;
                glGraphics.NonTextPolygonMode = PolygonMode.Line;
            }

            glGraphicsEraseFaces = new GLGraphics3D();
            glGraphicsEraseFaces.EraseFaces = true;
            glGraphicsEraseFaces.GraphicsConfig = (GraphicsConfig)glGraphics.GraphicsConfig.Clone();
            glGraphicsEraseFaces.GraphicsConfig.FixedForegroundColor = glGraphics.GraphicsConfig.BackColor;

            transformationProvider = new SimpleTransformationProvider3D();
            transformationProvider.IsPerspective = true;
            if (false) {
                // Use this for a more 2D style of display where the model fits the control more tightly.
                transformationProvider.IsPerspective = false;
                transformationProvider.ModelBoundsFitType = ModelBoundsFitType.BoundsXY;
            }

            transformationProvider.TransformsChanged += new EventHandler(transformationProvider_TransformsChanged);
            panInteractor = new SimplePanInteractor(transformationProvider);
            rotateInteractor = new SimpleRotateInteractor(transformationProvider);
            rectZoomInteractor = new SimpleRectZoomInteractor(transformationProvider);
            zoomWheelInteractor = new SimpleZoomWheelInteractor(transformationProvider);
            rectZoomInteractorDrawable = new SimpleRectZoomInteractorGLDrawable(rectZoomInteractor);

            if (components == null) {
                components = new Container();
            }
            // Add to components so the OpenGL graphics object is properly disposed.
            components.Add(new DisposableComponentContainer(glGraphics));
            components.Add(new DisposableComponentContainer(glGraphicsEraseFaces));
        }

        private void GlGraphicsOnBeforeDrawScene(object sender, EventArgs eventArgs) {
            if (renderMode == RenderMode.HiddenWireframe) {
                // The hidden wireframe rendering uses a combination of stencil buffer 
                // for the face rendering and z-offset on the wireframe rendering.
                GL.Enable(Capability.StencilTest);
                GL.StencilFunc(StencilFunction.Always, 0, 1);
                GL.StencilOp(StencilOperation.Invert, StencilOperation.Invert, StencilOperation.Invert);
                GL.Disable(Capability.Lighting);

                GL.PolygonMode(CullFaceMode.FrontAndBack, PolygonMode.Fill);
                double offset = 2e-3 * (bounds.Delta.GetLength());
                SetTransformations(glGraphics.RenderingContext, transformationProvider, GetClientRectangle2D(), -offset);
                glGraphicsEraseFaces.DrawSceneHelper();
                SetTransformations(glGraphics.RenderingContext, transformationProvider, GetClientRectangle2D(), 0d);

                GL.Disable(Capability.StencilTest);
                GL.DepthFunc(ComparisonFunction.LessEqual);
                GL.Enable(Capability.Lighting);
            }
        }

        private void GlGraphicsOnAfterDrawScene(object sender, EventArgs eventArgs) {

            // Let the current interactor draw itself if active.
            if (currentInteractorDrawable != null) {
                Matrix4D i = Matrix4D.Identity;
                Matrix4D s = Transformation4D.GetScaleAndTranslateTransform(
                    new Point2D(ClientRectangle.Left, ClientRectangle.Bottom),
                    new Point2D(ClientRectangle.Right, ClientRectangle.Top), 
                    new Point2D(-1, -1),
                    new Point2D(1, 1)
                );

                glGraphics.RenderingContext.MakeCurrent();
                GL.MatrixMode(MatrixMode.Projection);
                GL.LoadMatrixd(ref s);
                GL.MatrixMode(MatrixMode.ModelView);
                GL.LoadMatrixd(ref i);

                currentInteractorDrawable.Draw(new GraphicsHelper(), GetInteractionContext());

                GL.MatrixMode(MatrixMode.Projection);
                GL.LoadMatrixd(ref canonicalProjectionTransform);
                GL.MatrixMode(MatrixMode.ModelView);
                GL.LoadMatrixd(ref modelViewTransform);
            }
        }

        [DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden)]
        public DxfModel Model {
            get { 
                return model; 
            }
            set { 
                model = value;
                if (model != null) {
                    InitGLGraphics();

                    BoundsCalculator boundsCalculator = new BoundsCalculator(bounds);
                    bounds.Reset();
                    boundsCalculator.GetBounds(model, Matrix4D.Identity);

                    // For drawings where the offset is large compared to its size it might cause precision problems.
                    // Transforming the whole drawing to the center prevents these problems.
                    //Matrix4D transform = Transformation4D.Translation(Point3D.Zero - bounds.Center);
                    //TransformConfig transformConfig = new TransformConfig();
                    //foreach (DxfEntity entity in model.Entities) {
                    //    entity.TransformMe(transformConfig, transform);
                    //}
                    //bounds.Transform(transform);

                    transformationProvider.ResetTransforms(bounds);
                    Invalidate();
                }
            }
        }

        public Bounds3D ModelBounds {
            get { return bounds; }
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            handleCreated = true;

            PixelFormatDescriptor pfd = PixelFormatDescriptor.RGBA;
            pfd.Flags |= PFD.Flags.DrawToWindow | PFD.Flags.DoubleBuffer;
            pfd.AccumBits = 64; // Set this if antialiasing is required.
            if (renderMode == RenderMode.HiddenWireframe) {
                pfd.StencilBits = 1;
            }
            glGraphics.Initialize(RenderingContext.FromWindowHandle(Handle, pfd));
            glGraphicsEraseFaces.Initialize(glGraphics.RenderingContext);

            if (model != null) {
                InitGLGraphics();
            }
        }

        public void InitGLGraphics() {
            if (handleCreated) {
                DateTime start = DateTime.UtcNow;
                GLUtil.InitGLGraphics(
                    glGraphics,
                    model,
                    bounds,
                    new Size2D(ClientSize.Width, ClientSize.Height)
                    );
                if (renderMode == RenderMode.HiddenWireframe) {
                    GL.Enable(Capability.StencilTest);
                    GL.Clear(ClearBufferFlags.StencilBuffer);

                    GLUtil.InitGLGraphics(
                        glGraphicsEraseFaces,
                        model,
                        bounds,
                        new Size2D(ClientSize.Width, ClientSize.Height)
                        );
                } else if (renderMode == RenderMode.Wireframe) {
                    GL.PolygonMode(CullFaceMode.FrontAndBack, PolygonMode.Line);
                }
                DateTime end = DateTime.UtcNow;
                System.Diagnostics.Debug.WriteLine((end - start).TotalSeconds);
                CalculateModelViewAndProjectionTransform();

                Invalidate();
            }
        }

        protected override void OnHandleDestroyed(EventArgs e) {
            if (glGraphics != null) {
                glGraphics.Dispose();
                glGraphics = null;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            if (glGraphics != null) {
                CalculateModelViewAndProjectionTransform();
                glGraphics.Resize(ClientSize.Width, ClientSize.Height);
                Invalidate();
            }
        }

        // Don't paint the background.
        protected override void OnPaintBackground(PaintEventArgs e) {
        }

        protected override void OnPaint(PaintEventArgs e) {
            glGraphics.Paint(ClientSize.Width, ClientSize.Height);
        }

        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            mouseClickLocation = e.Location;
            shiftPressed = ModifierKeys == Keys.Shift;
            currentInteractor = null;
            if (shiftPressed) {
                currentInteractor = rectZoomInteractor;
                currentInteractorDrawable = rectZoomInteractorDrawable;
            } else if (e.Button == MouseButtons.Left) {
                currentInteractor = rotateInteractor;
            } else if (e.Button == MouseButtons.Middle) {
                currentInteractor = panInteractor;
            }
            if (currentInteractor != null) {
                currentInteractor.Activate();
                currentInteractor.ProcessMouseButtonDown(new CanonicalMouseEventArgs(e), GetInteractionContext());
            }
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if (currentInteractor != null) {
                currentInteractor.ProcessMouseMove(new CanonicalMouseEventArgs(e), GetInteractionContext());
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);

            if (currentInteractor != null) {
                currentInteractor.ProcessMouseButtonUp(new CanonicalMouseEventArgs(e), GetInteractionContext());
                currentInteractor.Deactivate();
                currentInteractor = null;
            }
            // Use shift key for rectangle zoom.
            if (shiftPressed) {
                Invalidate();
            } else if (e.Button == MouseButtons.Left) {
                // Select entity at mouse location if mouse didn't move
                // and show entity in property grid.
                if (mouseClickLocation == e.Location) {
                    Point2D referencePoint = new Point2D(e.X, e.Y);
                    double distance;
                    IList<RenderedEntityInfo> closestEntities =
                        EntitySelector.GetClosestEntities(
                            model,
                            GraphicsConfig.AcadLikeWithBlackBackground,
                            projectionTransform * modelViewTransform,
                            referencePoint,
                            out distance
                        );
                    if (closestEntities.Count > 0) {
                        DxfEntity entity = closestEntities[0].Entity;
                        OnEntitySelected(new EntityEventArgs(entity));
                    }
                }
            }
            currentInteractorDrawable = null;
        }

        protected override void OnMouseWheel(MouseEventArgs e) {
            base.OnMouseWheel(e);

            zoomWheelInteractor.Activate();
            zoomWheelInteractor.ProcessMouseWheel(new CanonicalMouseEventArgs(e), GetInteractionContext());
            zoomWheelInteractor.Deactivate();

            Invalidate();
        }

        protected virtual void OnEntitySelected(EntityEventArgs e) {
            if (EntitySelected != null) {
                EntitySelected(this, e);
            }
        }

        /// <summary>
        /// Sets the OpenGL transformations for specified rendering context.
        /// </summary>
        public void SetTransformations(Size2D window, RenderingContext rc) {
            SimpleTransformationProvider3D t = (SimpleTransformationProvider3D)transformationProvider.Clone();
            Rectangle2D rect = new Rectangle2D(1d, 1d, window.X, window.Y);
            SetTransformations(rc, t, rect, 0d);
        }

        private void SetTransformations(RenderingContext rc, SimpleTransformationProvider3D t, Rectangle2D rect, double zOffset) {
            t.ViewWindow = rect;
            modelViewTransform = Matrix4D.Identity;
            canonicalProjectionTransform = Matrix4D.Identity;
            projectionTransform = Matrix4D.Identity;
            if (model != null && bounds != null) {
                canonicalProjectionTransform = t.CanonicalProjectionTransform;
                projectionTransform = t.ProjectionTransform;
                modelViewTransform = t.WorldTransform;
            }
            if (rc != null) {
                rc.MakeCurrent();
            }
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadMatrixd(ref canonicalProjectionTransform);
            GL.MatrixMode(MatrixMode.ModelView);
            modelViewTransform = Transformation4D.Translation(0d, 0d, zOffset) * modelViewTransform;
            GL.LoadMatrixd(ref modelViewTransform);
        }

        private void CalculateModelViewAndProjectionTransform() {
            if (!updatingTransforms && glGraphics != null) {
                updatingTransforms = true;
                SetTransformations(glGraphics.RenderingContext, transformationProvider, GetClientRectangle2D(), 0d);
                updatingTransforms = false;
            }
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
            if (!updatingTransforms) {
                CalculateModelViewAndProjectionTransform();
                Invalidate();
            }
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
