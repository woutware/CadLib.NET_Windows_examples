#region (C) Wout Ware 2026
//
// File: MainForm.cs
//
// (c) 2026 Wout Ware All Rights Reserved.
//
#endregion

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

using WW.Cad.Model;
using WW.Cad.Model.Entities;
using WW.Math;

namespace DxfViewExample {
    /// <summary>
    /// The main form with a property grid on the left
    /// and a DXF view control on the right.
    /// </summary>
    public partial class MainForm : Form {
        public MainForm(DxfModel model) {
            InitializeComponent();

            viewControl.Model = model;
        }

        private void viewControl_EntitySelectionChanged(object sender, EventArgs e) {
            List<object> entities = new List<object>(viewControl.SelectedEntities.Count);
            foreach (var entityInfo in viewControl.SelectedEntities) {
                entities.Add(entityInfo.Entity);
            }

            propertyGrid.SelectedObjects = entities.ToArray();
        }

        /// <summary>
        /// Display the model space coordinates while the user moves the mouse pointer over the view control.
        /// </summary>
        private void viewControl_MouseMove(object sender, MouseEventArgs e) {
            Point2D point = viewControl.GetModelSpaceCoordinates(new Point2D(e.X, e.Y));
            coordinatesLabel.Text = string.Format("{0:0.000}, {1:0.000}", point.X, point.Y);
        }
    }
}
