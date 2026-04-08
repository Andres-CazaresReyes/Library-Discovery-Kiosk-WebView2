Primo WebView2 Kiosk App

Setup, Build, Publish, and Auto-Start Instructions
________________________________________
What you need (one-time setup)
Install the .NET SDK
1.	Download and install .NET 8 SDK:
https://dotnet.microsoft.com/en-us/download/dotnet
2.	Open PowerShell and confirm the install:

        dotnet --version
You should see a version number (for example: 8.0.xxx).
________________________________________
Install Visual Studio Code
1.	Download and install VS Code:
https://code.visualstudio.com/
2.	Open VS Code, go to Extensions (Ctrl+Shift+X), and install:

      •	C# Dev Kit (Microsoft)
        
      •	C# (Microsoft)
________________________________________
Create the WebView2 Kiosk App

Create a new WinForms project
1.	Open PowerShell (or the VS Code terminal).
2.	Run:

        mkdir PrimoKioskWebView
  	
        cd PrimoKioskWebView

        dotnet new winforms -n PrimoKioskWebView

        cd PrimoKioskWebView

        code .
4.	VS Code will open the project folder.
________________________________________
Add the WebView2 package

1. In the VS Code terminal:

       dotnet add package Microsoft.Web.WebView2
________________________________________
Replace Form1.cs

1.	In VS Code, open:

      •	PrimoKioskWebView > Form1.cs

2.	Replace everything in Form1.cs with the provided kiosk code.
________________________________________
Build and run
1. In the VS Code terminal:

       dotnet build

       dotnet run
        
2. Expected behavior:

      •	Fullscreen kiosk window
      
      •	Microsoft Edge (WebView2) rendering engine
      
      •	1 minute of inactivity returns to the home URL
      
      •	No browser UI (no tabs, address bar, or menus)

________________________________________________________________________________
________________________________________________________________________________
________________________________________________________________________________

Publish for the kiosk PC

1. Publish a release build

2. In the VS Code terminal:

       dotnet publish -c Release -r win-x64 --self-contained false

3. Locate the published files

4. The output folder will be:

      •	bin\Release\net8.0-windows\win-x64\publish\
________________________________________
Configure the app to run at startup

1. Choose a permanent folder for the app

2. Pick a location that will not move or be deleted.

      •	C:\Users\Public\PrimoKioskWebView\
________________________________________
Copy all app files to that folder

1. Copy everything from the publish folder into the chosen directory.

2. The folder should include:

      •	PrimoKioskWebView.exe

      •	DLL files

      •	runtimes folder

      •	PrimoKioskWebView.exe.WebView2 folder

      •	JSON files
   
3. All files must remain together in this folder.
________________________________________
Install the .NET Desktop Runtime

1.	Download and install .NET Desktop Runtime 10.0.2:

  	 •	https://dotnet.microsoft.com/en-us/download/dotnet
________________________________________
Add a shortcut to Startup

1.	Press Win + R
2.	Type:
3.	shell:startup
4.	In the Startup folder:

      •	Right-click and choose New → Shortcut

      •	Browse to:

      •	C:\Users\Public\PrimoKioskWebView\PrimoKioskWebView.exe

      •	Click Finish

The kiosk application will now launch automatically when the user logs in.
