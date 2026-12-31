using System;
using System.Collections.Generic;
using System.Windows.Forms;
using WW.Actions;

namespace WinFormsViewExample {
    /// <summary>
    /// This is a very basic interactor that shows the position when the user presses a key.
    /// </summary>
    public class ShowPositionInteractor : Interactor {
        public override bool ProcessKeyDown(
            CanonicalMouseEventArgs e, 
            System.Windows.Input.Key key, 
            System.Windows.Input.ModifierKeys modifierKeys, 
            InteractionContext context
        ) {
            MessageBox.Show(e.GetWcsPosition(context).ToString());
            return true;
        }

        public override string Name {
            get { return "show position interactor"; }
        }
    }
}
