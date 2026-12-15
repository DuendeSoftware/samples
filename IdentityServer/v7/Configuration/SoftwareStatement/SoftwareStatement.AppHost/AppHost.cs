// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = DistributedApplication.CreateBuilder(args);

var idp = builder.AddDotnetProject("identityserverhost", "../../IdentityServerHost/IdentityServer.csproj");

var configuration = builder.AddDotnetProject("configuration-api", "../Configuration/Configuration.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("simple-api", "../../../Apis/SimpleApi/SimpleApi.csproj")
    .WaitFor(idp);

builder.AddDotnetProject("console-dcr-client", "../ConsoleDcrClient/ConsoleDcrClient.csproj")
    .WaitFor(idp)
    .WaitFor(configuration);

idp.WithCommand(
    name: "seed",
    displayName: "Seed Database",
    executeCommand: async (context) =>
    {
        var projectMetadata = idp.Resource.GetProjectMetadata();
        var projectPath = projectMetadata.ProjectPath;
        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{projectPath}\" --no-build -- /seed",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        process.Start();
        await process.WaitForExitAsync(context.CancellationToken);

        if (process.ExitCode == 0)
        {
            return CommandResults.Success();
        }
        else
        {
            var error = await process.StandardError.ReadToEndAsync();
            return CommandResults.Failure(error);
        }
    },
    commandOptions: new CommandOptions
    {
        IconName = "DatabaseArrowUp",
        IsHighlighted = true
    });

builder.Build().Run();
