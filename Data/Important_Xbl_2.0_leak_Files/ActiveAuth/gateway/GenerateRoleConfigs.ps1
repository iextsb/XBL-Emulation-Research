param([parameter(Mandatory = $true, HelpMessage = "You must provide the path to a template config file. Example: web.config.hf")][string]$templateConfigPath, 
[parameter(Mandatory = $true, HelpMessage = "You must provide the path to a role manifest file.  Example: RoleConfigurationManifest.xml")][string]$roleManifestPath, 
[parameter(Mandatory = $true, HelpMessage = "You must provide the path to an output directory.  Example: .\Generated")][string]$outputRoleConfigsPath)

$ErrorActionPreference = [System.Management.Automation.ActionPreference]::Stop

Function ShowUsage()
{
    $scriptName = $MyInvocation.ScriptName
    Write-Host "Usage : $scriptName <path to template config file> <path to role manifest file> <output directory>"
}

Function OutputParams()
{
    Write-Host "templateConfigPath = $script:templateConfigPath"
    Write-Host "roleManifestPath = $script:roleManifestPath"
    Write-Host "outputRoleConfigsPath = $script:outputRoleConfigsPath"
}

Function VerifyParams()
{    
    if([System.String]::IsNullOrEmpty($script:templateConfigPath) -or 
       [System.String]::IsNullOrEmpty($script:roleManifestPath) -or
       [System.String]::IsNullOrEmpty($script:outputRoleConfigsPath))
    {
        Write-Host "Arguments must be non-Null or Empty"
        ShowUsage
        Exit 1
    }
    
    if(![System.IO.File]::Exists($script:templateConfigPath) -or 
       ![System.IO.File]::Exists($script:roleManifestPath))
    {
        Write-Host "One or more input files do not exist. Please check file paths."
        ShowUsage
        Exit 1
    }
}

Function ProcessRole([System.Xml.XmlElement]$role)
{
      $rolename = $role.getAttribute("name")
      $roleconfigfile = $role.getAttribute("outputConfigFileName")
      Write-Host
      Write-Host "Processing role $rolename to generate $roleconfigfile..."
      Write-Host

      $settingsfileprefix = $role.getAttribute("settingsFilePrefix")
      Write-Host
      Write-Host "$rolename will also generate a settings file with prefix $settingsFilePrefix for $roleconfigfile if configured..."
      Write-Host
            
      $appsettings = $role.selectSingleNode("appSettings").get_InnerXml()
      Write-Host "AppSettings = $appsettings"
      Write-Host
      
      $modules = $role.selectSingleNode("modules").get_InnerXml()
      Write-Host "modules = $modules"
      Write-Host
      
      $configSections = $role.selectSingleNode("configSections").get_InnerXml()
      Write-Host "configSections = $configSections"
      Write-Host

      $configSections = $role.selectSingleNode("configSections").get_InnerXml()
      Write-Host "configSections = $configSections"
      Write-Host
      
      $configSectionDefinitions = $role.selectSingleNode("configSectionDefinitions").get_InnerXml()
      Write-Host "configSectionDefinitions = $configSectionDefinitions"
      Write-Host      
      
      [System.Xml.XmlDocument] $xd = new-object System.Xml.XmlDocument
      $file = resolve-path($script:templateConfigPath)
      $xd.load($file)
      
      $srcconfigSections = $xd.selectnodes("/configuration/configSections")
      foreach ($srcconfigSection in $srcconfigSections) {
     
        $newconfigSections = $srcconfigSection.get_InnerXml() + $configSections
        Write-Host "Resulting configSections = $newconfigSections"
        Write-Host
            
        $srcconfigSection.set_InnerXml($newconfigSections)
      }
      
      $srcappsettings = $xd.selectnodes("/configuration/appSettings")
      foreach ($appsetting in $srcappsettings) {
        $newappsettings = $appsetting.get_InnerXml() + $appsettings
        Write-Host "Resulting appSettings = $newappsettings"
        Write-Host        
            
        $settingsFileAttr = $appsetting.getAttribute("file")
        if (![System.String]::IsNullOrEmpty($settingsFileAttr))
        {
            # Write appsettings to the specified settings file
            [System.Xml.XmlDocument] $sxd = new-object System.Xml.XmlDocument
            $settingelement = $sxd.CreateElement("appSettings")
            $settingelement.set_InnerXml($appsettings)
            $sxd.AppendChild($settingelement) | Out-Null
            
            $soutputfile = [System.IO.Path]::Combine($script:outputRoleConfigsPath, $settingsFilePrefix+$settingsFileAttr)      
            Write-Host "Writing settings file $soutputfile..."
            Write-Host
            $sxd.save($soutputfile)
        }
        else
        {
            # Write appsettings to the config file itself
            $appsetting.set_InnerXml($newappsettings)
        }
      }
      
      $srcmodules = $xd.selectnodes("/configuration/*/modules")
      foreach ($srcmodule in $srcmodules) {
     
        $newmodules = $srcmodule.get_InnerXml() + $modules
        Write-Host "Resulting modules = $newmodules"
        Write-Host
            
        $srcmodule.set_InnerXml($newmodules)
      }
      
      # Now write the configuration section definitions
      $configElement = $xd.selectSingleNode("/configuration")
      $configElement.set_InnerXml($configElement.get_InnerXml() + $configSectionDefinitions)
      
      $outputfile = [System.IO.Path]::Combine($script:outputRoleConfigsPath, $roleconfigfile)      
      Write-Host "Writing $outputfile..."
      $xd.save($outputfile)
}

Function Main()
{
    Write-Host
    Write-Host "Parameters passed on Command Line:"
    OutputParams
    Write-Host
    VerifyParams

    [System.Xml.XmlDocument] $xd = new-object System.Xml.XmlDocument
    $file = resolve-path($script:roleManifestPath)
    $xd.load($file)
    $rolelist = $xd.selectnodes("/Roles/Role") # XPath is case sensitive
    foreach ($role in $rolelist) {
      ProcessRole $role
    }

    Exit 0
}

Main