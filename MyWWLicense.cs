namespace WW {
    public static class MyWWLicense {
        public static void Set() {
            // For this application to work you will need a trial license.
            // The MyAppKeyPair.snk linked in the project is not present in the repository, 
            // you should generate your own strong name key and keep it private.
            // The MyAppKeyPair.snk file is expected to be at path ..\..\MyAppKeyPair.snk
            // (the parent directory of the repository root directory).
            //
            // 1) You can generate a strong name key with the following command in the Visual Studio command prompt:
            //     sn -k MyAppKeyPair.snk
            //
            // 2) The next step is to extract the public key file from the strong name key (which is a key pair):
            //     sn -p MyAppKeyPair.snk MyAppPublicKey.snk
            //
            // 3) Display the public key token for the public key: 	
            //     sn -t MyAppPublicKey.snk
            //
            // 4) Go to the project properties Signing tab (or Build -> signing in VS2022), 
            //    and check the "Sign the assembly" checkbox, and choose the strong name key you created.
            //
            // 5) Register and get your trial license from https://www.woutware.com/SoftwareLicenses.
            //    Enter your strong name key public key token that you got at step 3.
            WW.WWLicense.SetLicense("<license string>");
        }
    }
}
