#region (C) Wout Ware 2007
//
// File: DxfOpenGLViewExample.cs
//
// (c) 2007 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

using WW.Cad.Base;
using WW.Cad.Drawing;
using WW.Cad.Drawing.OpenGL;
using WW.Cad.IO;
using WW.Cad.Model;
using WW.Math;
using WW.OpenGL;
using WW.OpenGL.Win;

namespace WW.Examples {
    /// <summary>
    /// A basic DXF OpenGL viewer example.
    /// The model is spinning around its y-axis.
    /// </summary>
    public partial class OpenGLViewExample : Form {
        private DxfModel model;
        private GLGraphics3D glGraphics;
        private Bounds3D bounds;
        private Timer rotationTimer = new Timer();
        private double angle;
        
        public OpenGLViewExample(string filename)
        {
            InitializeComponent();
            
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
            
            glGraphics = new GLGraphics3D();

            BoundsCalculator boundsCalculator = new BoundsCalculator();
            boundsCalculator.GetBounds(model, Matrix4D.Identity);
            bounds = boundsCalculator.Bounds;

            rotationTimer.Interval = 100;
            rotationTimer.Tick += new EventHandler(rotationTimer_Tick);
            rotationTimer.Start();
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            PixelFormatDescriptor pfd = PixelFormatDescriptor.RGBA;
            pfd.Flags |= PFD.Flags.DrawToWindow | PFD.Flags.DoubleBuffer;
            pfd.AccumBits = 64; // Set this if antialiasing is required.
            glGraphics.Initialize(RenderingContext.FromWindowHandle(Handle, pfd));

            if (model != null) {
                //Set up OpenGL related characteristics
                GL.ClearColor(0f, 0f, 0f, 0f);
                GL.ClearAccum(0f, 0f, 0f, 0f);
                GL.Enable(Capability.DepthTest);
                GL.DepthFunc(ComparisonFunction.LessEqual);
                GL.Disable(Capability.CullFace);
                GL.Enable(Capability.ColorMaterial);
                GL.ColorMaterial(ColorMaterialFace.FrontAndBack, ColorMaterialParameter.AmbientAndDiffuse);
                GL.LightModeli(LightModelParameter.Ambient, true);
                GL.Hint(HintTarget.PerspectiveCorrection, HintMode.Nicest);

                GL.ShadeModel(ShadingModel.Smooth);

                SetModelViewTransform();

                // Add some global illumination.
                GL.LightModelfv(LightModelParameter.Ambient, new float[] { 0.5f, 0.5f, 0.5f, 1f });
                GL.LightModeli(LightModelParameter.TwoSide, true);

                GL.Lightfv(LightName.Light0, LightParameter.Diffuse, new float[] { 1f, 1f, 1f, 1f });

                GL.Lightfv(LightName.Light0, LightParameter.Specular, 0f, 0f, 0f, 0f);
                Point3D lightPosition = new Point3D(0d, 0d, bounds.Delta.GetLength());
                GL.Lightfv(
                    LightName.Light0,
                    LightParameter.Position,
                    new float[] { 
                            (float)lightPosition.X, 
                            (float)lightPosition.Y,
                            (float)lightPosition.Z,
                            1f
                        }
                );
                GL.Enable(LightName.Light0);

                GL.Hint(HintTarget.PerspectiveCorrection, HintMode.Nicest);

                // Create the drawables.
                glGraphics.CreateDrawables(model, Matrix4D.Identity);
                glGraphics.EndDrawableCreation();
                UpdateProjectionTransform();
                glGraphics.Resize(ClientSize.Width, ClientSize.Height);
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

        private void rotationTimer_Tick(object sender, EventArgs e)
        {
            angle += System.Math.PI / 20d;
            if (angle > (System.Math.PI * 2d))
            {
                angle = 0d;
            }
            glGraphics.RenderingContext.MakeCurrent();
            SetModelViewTransform();
            Invalidate();
        }

        private void SetModelViewTransform()
        {
            Vector3D boundsDelta = bounds.Delta;
            double boundsDeltaLength = boundsDelta.GetLength();
            double cameraDistance = 2d * boundsDeltaLength;
            GL.MatrixMode(MatrixMode.ModelView);
            Matrix4D m;
            if (System.Math.Abs(bounds.Delta.Z) < 1e-3) {
                m =
                    Transformation4D.Translation(0d, 0d, -cameraDistance) *
                    Transformation4D.RotateX(System.Math.PI * 30d / 180d) * // Tilt the model a bit to get a nice 3D view.
                    Transformation4D.RotateY(angle) * // Rotate around its Y-axis.
                    Transformation4D.Translation(-(Vector3D)bounds.Center); // Move the model center to the origin.
            } else {
                m =
                    Transformation4D.Translation(0d, 0d, -cameraDistance) *
                    Transformation4D.RotateX(-System.Math.PI * 60d / 180d) * // Tilt the model a bit to get a nice 3D view.
                    Transformation4D.RotateZ(angle) * // Rotate around its Z-axis.
                    Transformation4D.Translation(-(Vector3D)bounds.Center); // Move the model center to the origin.
            }
            GL.LoadMatrixd(ref m);
        }

        private void UpdateProjectionTransform()
        {
            Vector3D boundsDelta = bounds.Delta;
            double boundsDeltaLength = boundsDelta.GetLength();
            double cameraDistance = 2d * boundsDeltaLength;

            // Choose the frontClip / backClip ration as large as possible for highest possible depth buffer precision.
            double frontClip = 0.4d * cameraDistance;
            double backClip = 1.6d * cameraDistance;

            // Scale such that front plane rectangle always fits the screen without distorting the image.
            double frontPlaneDx = boundsDeltaLength;
            double frontPlaneDy = boundsDeltaLength;
            double width = (double)ClientSize.Width;
            double height = (double)ClientSize.Height;
            // See if the screen width or height is the limiting factor.
            if (width / height > frontPlaneDx / frontPlaneDy) {
                frontPlaneDx *= (width / height) / (frontPlaneDx / frontPlaneDy);
            } else {
                frontPlaneDy *= (frontPlaneDx / frontPlaneDy) / (width / height);
            }

            // mu is the angle between a line pointing out of the camera in z direction and 
            // the plane through the camera and the right-hand edge of the display.
            double cotanMu = 1.5d * boundsDeltaLength / (0.5d * frontPlaneDx);
            // nu is the angle between the same line and the plane through the camera and 
            // the top edge of the display.
            double cotanNu = 1.5d * boundsDeltaLength / (0.5d * frontPlaneDy);
            Matrix4D projectionTransform =
                Transformation4D.GetPerspectiveProjectionTransform(
                    cotanMu,
                    cotanNu,
                    frontClip,
                    backClip
                );
            // Use transformation below for orthographic projection (parallel projection).
            //Matrix4D projectionTransform =
            //    Transformation4D.GetOrthographicProjectionTransform(
            //        -0.5d * frontPlaneDx,
            //        0.5d * frontPlaneDx,
            //        -0.5d * frontPlaneDy,
            //        0.5d * frontPlaneDy,
            //        frontClip,
            //        backClip
            //    );
            if (glGraphics.RenderingContext != null) {
                glGraphics.RenderingContext.MakeCurrent();
                GL.MatrixMode(MatrixMode.Projection);
                GL.LoadMatrixd(ref projectionTransform);
            }
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            if (glGraphics != null) {
                UpdateProjectionTransform();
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
    }
}
