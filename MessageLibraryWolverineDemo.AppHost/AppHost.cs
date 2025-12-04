var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.MessageLibraryWolverineDemo>("messagelibrarywolverinedemo");

builder.Build().Run();
