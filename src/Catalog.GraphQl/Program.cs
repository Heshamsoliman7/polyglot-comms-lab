using Catalog.GraphQl.GraphQl;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// --- GraphQL server: schema-first types, DataLoader batching, cursor
//     pagination/filtering/sorting middleware, and in-memory pub/sub for
//     subscriptions (swap AddInMemorySubscriptions() for AddRedis()/Kafka
//     in a multi-instance deployment). --------------------------------------
builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddSubscriptionType<Subscription>()
    .AddInMemorySubscriptions()
    .AddFiltering()
    .AddSorting()
    .AddProjections()
    // Caps query depth/complexity so a malicious or accidental deeply
    // nested query cannot exhaust server resources - a common GraphQL
    // pitfall REST/gRPC don't have to think about.
    .AddMaxExecutionDepthRule(15)
    .ModifyRequestOptions(o => o.IncludeExceptionDetails = builder.Environment.IsDevelopment());

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGraphQL("/graphql");

app.Run();

public partial class Program;
