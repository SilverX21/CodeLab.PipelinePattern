var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.CodeLab_PipelinePattern_Api>("codelab-pipelinepattern-api");

builder.Build().Run();
