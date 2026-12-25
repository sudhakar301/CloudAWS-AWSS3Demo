
using Amazon;
using Amazon.Extensions.NETCore.Setup;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.S3;
using Amazon.SimpleEmailV2;
using Amazon.SQS;
using AWSS3Demo;
using S3Consumer.Services;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

AWSOptions awsOptions = builder.Configuration.GetAWSOptions();
builder.Services.AddDefaultAWSOptions(awsOptions);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddAWSService<IAmazonS3>();
builder.Services.AddAWSService<IAmazonSQS>();
builder.Services.AddSingleton<FileProcessor>();
builder.Services.AddHostedService<SqsConsumerService>();
builder.Services.AddAWSService<IAmazonSimpleEmailServiceV2>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    const string profileName = "newaccount"; // as in ~/.aws/credentials or config
    var region = RegionEndpoint.APSouth1;           // a region your organization allows

    var chain = new CredentialProfileStoreChain();
    if (!chain.TryGetAWSCredentials(profileName, out AWSCredentials credentials))
        throw new InvalidOperationException($"AWS profile '{profileName}' was not found.");

    return new AmazonS3Client(credentials, region);
});
builder.Services.AddScoped<S3Service>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
