using Notifications.RabbitMq;
using Notifications.RabbitMq.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<RabbitMqConnectionManager>();
builder.Services.AddSingleton<IOutboxStore, InMemoryOutboxStore>();

// Ordering matters: topology must exist before publisher/consumer start.
builder.Services.AddHostedService<RabbitMqTopologyInitializer>();
builder.Services.AddHostedService<OutboxPublisherService>();
builder.Services.AddHostedService<NotificationsConsumerService>();
builder.Services.AddHostedService<DemoOrderEventProducer>();

var host = builder.Build();
host.Run();
