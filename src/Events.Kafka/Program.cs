using Events.Kafka;
using Events.Kafka.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection(KafkaOptions.SectionName));
builder.Services.AddSingleton<KafkaEventProducer>();
builder.Services.AddHostedService<KafkaEventConsumerService>();
builder.Services.AddHostedService<DemoOrderEventProducer>();

var host = builder.Build();
host.Run();
