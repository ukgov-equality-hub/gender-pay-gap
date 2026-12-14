## Software to install
Install the following software:
* An IDE eg.
  * [Visual Studio](https://visualstudio.microsoft.com/) + [ReSharper](https://www.jetbrains.com/resharper/)  
    If you work for Softwire, read Softwire's guides about getting
    [licences for Visual Studio](https://swiki.softwire.com/display/Helpdesk/Visual+Studio) and
    [licences for ReSharper](https://swiki.softwire.com/display/Helpdesk/JetBrains+Licence+Keys)

  * [Rider](https://www.jetbrains.com/rider/)
    You may need to install ASP .NET Core Module as well. Please check [here](https://www.jetbrains.com/help/rider/Running_IISExpress.html)
    If you work for Softwire, read Softwire's guide about getting
    [licences for Rider](https://swiki.softwire.com/display/Helpdesk/JetBrains+Licence+Keys)

* Git
  * [Git for Windows](https://git-scm.com/download/win)

  * [GitKraken](https://www.gitkraken.com/) is really nice!  
    If you work for Softwire, read Softwire's guide about getting
    [licences for GitKraken](https://swiki.softwire.com/display/Helpdesk/GitKraken)
    (although you should be able to use the free version for this project, because it's an open-source repo)

* .NET 11 SDK  
  [Download the .NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)  
  (or run `winget install Microsoft.DotNet.SDK.11`)  
  You'll also need the Entity Framework Core tool for database migrations: `dotnet tool install --global dotnet-ef --version "11.*"`  
  If you use Visual Studio, you'll need Visual Studio 2026 or later (Visual Studio 2022 doesn't support .NET 11)

* Postgres  
  The latest version should be fine  
  [Download Postgres for Windows](https://www.postgresql.org/download/windows/)  
  **Note:** remember the username / password that you set during installation, you'll need it later!

* A database UI  
  I'd recommend [DataGrip](https://www.jetbrains.com/datagrip/)  
  You can use pgAdmin (which comes with Postgres), but DataGrip is better (in my opinion)  
  If you work for Softwire, read Softwire's guide about getting
  [licences for DataGrip](https://swiki.softwire.com/display/Helpdesk/JetBrains+Licence+Keys)

* Node Package Manger (NPM) (comes with Node.js)  
  [Download Node.js & npm](https://nodejs.org/en/download/)  
  If you're using Windows, you probably want to download the LTS installer from that page

* Terraform v1.3+ - 
  You can find installation instructions [here]('https://developer.hashicorp.com/terraform/tutorials/aws-get-started/install-cli')
  If you are installing Terraform using the binary, make sure you have added Terraform to your path (as described above)

* AWS CLI v2
  You can find installation instructions [here]('https://docs.aws.amazon.com/cli/latest/userguide/cli-chap-getting-started.html'). You will need to configure the AWS CLI with the credentials given to you by the your AWS administrator