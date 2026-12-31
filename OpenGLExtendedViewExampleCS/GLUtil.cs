using System;
using System.Collections.Generic;
using System.Text;
using WW.Cad.Drawing;
using WW.Cad.Drawing.OpenGL;
using WW.Cad.Drawing.Surface;
using WW.Cad.Model;
using WW.Drawing;
using WW.Math;
using WW.OpenGL;

namespace OpenGLExample {
    /// <summary>
    /// This class contains all OpenGL related initialization, ModelView transformation, 
    /// projection transformation and drawing code.
    /// </summary>
    public static class GLUtil {
        /// <summary>
        /// Sets up the lighting, and creates the OpenGL drawables.
        /// </summary>
        public static void InitGLGraphics(
            GLGraphics3D glGraphics, 
            DxfModel model, 
            Bounds3D bounds, 
            Size2D targetSize
        ) {
            //Set up OpenGL related characteristics
            ArgbColor backColor = glGraphics.GraphicsConfig.BackColor;
            const float s = 1f / 255f;
            GL.ClearColor(s * backColor.R, s * backColor.G, s * backColor.B, s * backColor.A);
            GL.ClearAccum(0f, 0f, 0f, 0f);
            GL.Enable(Capability.DepthTest);
            GL.DepthFunc(ComparisonFunction.LessEqual);
            GL.Disable(Capability.CullFace);
            GL.Enable(Capability.ColorMaterial);
            GL.ColorMaterial(ColorMaterialFace.FrontAndBack, ColorMaterialParameter.AmbientAndDiffuse);
            GL.LightModeli(LightModelParameter.Ambient, true);
            GL.Hint(HintTarget.PerspectiveCorrection, HintMode.Nicest);
            // Use either modulate or replace to make texture lighting working.
            GL.TexEnvi(
                TextureEnvironmentTarget.TextureEnvironment, 
                TextureEnvironmentParameterName.Mode,
                TextureEnvironmentMode.Modulate
            );

            GL.ShadeModel(ShadingModel.Smooth);

            // Add some global illumination.
            GL.LightModelfv(LightModelParameter.Ambient, new float[] { 0.5f, 0.5f, 0.5f, 1f });
            GL.LightModeli(LightModelParameter.TwoSide, true);

            GL.Lightfv(LightName.Light0, LightParameter.Diffuse, new float[] { 0.5f, 0.5f, 0.5f, 1f });

            GL.Lightfv(LightName.Light0, LightParameter.Specular, 0f, 0f, 0f, 0f);
            GL.MatrixMode(MatrixMode.ModelView);
            GL.LoadIdentity();
            Point3D lightPosition = Point3D.Zero;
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
            #region experimental rendering pipeline
            DrawContext.Surface drawContext = 
                new DrawContext.Surface.ModelSpace(
                    model,
                    glGraphics.GraphicsConfig,
                    Matrix4D.Identity, 
                    glGraphics.CharTriangulationCache);

            Graphics graphics = new Graphics();
            model.Draw(drawContext, graphics, graphics);
            
            ProcessedGraphics processedGraphics = new ProcessedGraphics();
            processedGraphics.Process(glGraphics.GraphicsConfig, graphics);

            glGraphics.CreateDrawables(processedGraphics);
            #endregion

            #region old rendering pipeline
            //glGraphics.CreateDrawables(model, Matrix4D.Identity);
            //glGraphics.EndDrawableCreation();
            #endregion

            glGraphics.Resize((int)Math.Ceiling(targetSize.X), (int)Math.Ceiling(targetSize.Y));
        }
    }

    public enum RenderMode {
        /// <summary>
        /// Normal rendering. Draw faces and lines.
        /// </summary>
        Normal,
        /// <summary>
        /// Only draw the wireframe.
        /// </summary>
        Wireframe,
        /// <summary>
        /// Draws the faces, to erase parts of the wireframe drawing to end up with a hidden wireframe rendering.
        /// </summary>
        HiddenWireframe
    }
}
