// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Azure.Monitor.OpenTelemetry.Exporter;
using Azure.Monitor.OpenTelemetry.Exporter.Internals.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using Xunit;
using System.Linq;

namespace Azure.Monitor.OpenTelemetry.AspNetCore.Tests
{
    /// <summary>
    /// These tests evaluate the initialization of AzureMonitor Distro and Exporter.
    /// </summary>
    public class InitializationTests
    {
        private const string TestConnectionString = $"InstrumentationKey=unitTest";
        private const string TestConnectionString2 = $"InstrumentationKey=unitTest-2";

        [Fact]
        public async Task VerifyCannotCallUseAzureMonitorTwice()
        {
            var serviceCollection = new ServiceCollection();

            serviceCollection.AddOpenTelemetry()
                .UseAzureMonitor()
                .UseAzureMonitor();

            var serviceProvider = serviceCollection.BuildServiceProvider();

            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider));
        }

        [Fact]
        public async Task VerifyCannotCallUseAzureMonitorExporterTwice()
        {
            var serviceCollection = new ServiceCollection();

            serviceCollection.AddOpenTelemetry()
                .UseAzureMonitorExporter()
                .UseAzureMonitorExporter();

            var serviceProvider = serviceCollection.BuildServiceProvider();

            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider));
        }

        [Fact]
        public async Task VerifyCannotCallUseAzureMonitorExporterAndUseAzureMonitor()
        {
            var serviceCollection = new ServiceCollection();
            var openTelemetryBuilder = serviceCollection.AddOpenTelemetry();

            openTelemetryBuilder.UseAzureMonitor();
            openTelemetryBuilder.UseAzureMonitorExporter();

            using var serviceProvider = serviceCollection.BuildServiceProvider();

            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider));
        }

        [Fact]
        public async Task VerifyCanCallAddAzureMonitorTraceExporterTwice()
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddAzureMonitorTraceExporter(x => x.ConnectionString = TestConnectionString)
                    .AddAzureMonitorTraceExporter(x => x.ConnectionString = TestConnectionString2));

            using var serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);
        }

        [Fact]
        public async Task VerifyCanCallAddAzureMonitorMetricExporterTwice()
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOpenTelemetry()
                .WithMetrics(builder => builder
                    .AddAzureMonitorMetricExporter(x => x.ConnectionString = TestConnectionString)
                    .AddAzureMonitorMetricExporter(x => x.ConnectionString = TestConnectionString2));

            using var serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);
        }

        [Fact]
        public async Task VerifyCanCallAddAzureMonitorLogExporterTwice()
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOpenTelemetry()
                .WithLogging(builder => builder
                    .AddAzureMonitorLogExporter(x => x.ConnectionString = TestConnectionString)
                    .AddAzureMonitorLogExporter(x => x.ConnectionString = TestConnectionString2));

            using var serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);
        }

        [Fact]
        public async Task VerifyCannotAddExportersAndUseAzureMonitor()
        {
            // Traces
            var serviceCollection1 = new ServiceCollection();
            serviceCollection1.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddAzureMonitorTraceExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitor(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider1 = serviceCollection1.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider1));

            // Metrics
            var serviceCollection2 = new ServiceCollection();
            serviceCollection2.AddOpenTelemetry()
                .WithMetrics(builder => builder
                    .AddAzureMonitorMetricExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitor(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider2 = serviceCollection2.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider2));

            // Logs
            var serviceCollection3 = new ServiceCollection();
            serviceCollection3.AddOpenTelemetry()
                .WithLogging(builder => builder
                    .AddAzureMonitorLogExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitor(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider3 = serviceCollection3.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider3));
        }

        [Fact]
        public async Task VerifyCannotAddExporterAndUseAzureMonitorExporter()
        {
            // Traces
            var serviceCollection1 = new ServiceCollection();
            serviceCollection1.AddOpenTelemetry()
                .WithTracing(builder => builder
                    .AddAzureMonitorTraceExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitorExporter(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider1 = serviceCollection1.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider1));

            // Metrics
            var serviceCollection2 = new ServiceCollection();
            serviceCollection2.AddOpenTelemetry()
                .WithMetrics(builder => builder
                    .AddAzureMonitorMetricExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitorExporter(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider2 = serviceCollection2.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider2));

            // Logs
            var serviceCollection3 = new ServiceCollection();
            serviceCollection3.AddOpenTelemetry()
                .WithLogging(builder => builder
                    .AddAzureMonitorLogExporter(x => x.ConnectionString = TestConnectionString))
                .UseAzureMonitorExporter(x => x.ConnectionString = TestConnectionString2);

            using var serviceProvider3 = serviceCollection1.BuildServiceProvider();
            await Assert.ThrowsAsync<NotSupportedException>(async () => await StartHostedServicesAsync(serviceProvider3));
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task VerifyUseAzureMonitor(bool enableLiveMetrics, bool enableTraceExport)
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOpenTelemetry()
                .UseAzureMonitor(options => {
                    options.ConnectionString = TestConnectionString;
                    options.EnableLiveMetrics = enableLiveMetrics;
                    options.EnableTraceExport = enableTraceExport;
                });

            using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);

            EvaluationHelper.EvaluateTracerProvider(
                serviceProvider: serviceProvider,
                expectedLiveMetricsProcessor: enableLiveMetrics,
                expectedProfilingSessionTraceProcessor: true,
                hasInstrumentations: true,
                expectedAzureMonitorTraceExporter: enableTraceExport);

            EvaluationHelper.EvaluateMeterProvider(serviceProvider);

            EvaluationHelper.EvaluateLoggerProvider(serviceProvider, enableLiveMetrics);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task VerifyDistroTraceExportPreservesMetricsAndLogs(bool enableTraceExport)
        {
            string[] expectedTraceNames = [];
            if (enableTraceExport)
                expectedTraceNames = ["dropped", "included"];

            TraceExportScenarioResult result = await RunTraceExportScenarioAsync(
                builder => builder.UseAzureMonitor(options =>
                {
                    options.ConnectionString = TestConnectionString;
                    options.DisableOfflineStorage = true;
                    options.EnableLiveMetrics = false;
                    options.EnableTraceExport = enableTraceExport;
                    options.SamplingRatio = 1.0F;
                    options.TracesPerSecond = null;
                }),
                expectedDistroTraceExporter: enableTraceExport);
            VerifyTraceExportResults(result, expectedTraceNames);
        }

        [Fact]
        public async Task VerifyManualTraceExportPreservesMetricsAndLogs()
        {
            string[] expectedTraceNames = ["dropped", "included"];
            TraceExportScenarioResult result = await RunTraceExportScenarioAsync(
                builder =>
                {
                    builder.UseAzureMonitor(options =>
                    {
                        options.ConnectionString = TestConnectionString;
                        options.DisableOfflineStorage = true;
                        options.EnableLiveMetrics = false;
                        options.EnableTraceExport = false;
                        options.SamplingRatio = 1.0F;
                        options.TracesPerSecond = null;
                    });

                    var exporter = new AzureMonitorTraceExporter(new AzureMonitorExporterOptions
                    {
                        ConnectionString = TestConnectionString,
                        DisableOfflineStorage = true,
                        SamplingRatio = 1.0F,
                        TracesPerSecond = null
                    });
                    builder.WithTracing(tracing => tracing.AddProcessor(new BatchActivityExportProcessor(exporter)));
                },
                expectedDistroTraceExporter: false,
                expectedManualTraceExporter: true);
            VerifyTraceExportResults(result, expectedTraceNames);
        }

        [Fact]
        public async Task VerifyStandardMetricsStillObserveActivitiesWhenCustomProcessorOmitsThem()
        {
            var selectionTag = "selected";
            TraceExportScenarioResult result = await RunTraceExportScenarioAsync(
                builder =>
                {
                    builder.UseAzureMonitor(options =>
                    {
                        options.ConnectionString = TestConnectionString;
                        options.DisableOfflineStorage = true;
                        options.EnableLiveMetrics = false;
                        options.EnableTraceExport = false;
                        options.SamplingRatio = 1.0F;
                        options.TracesPerSecond = null;
                    });

                    var exporter = new AzureMonitorTraceExporter(new AzureMonitorExporterOptions
                    {
                        ConnectionString = TestConnectionString,
                        DisableOfflineStorage = true,
                        SamplingRatio = 1.0F,
                        TracesPerSecond = null
                    });
                    builder.WithTracing(tracing => tracing.AddProcessor(new SelectedActivityExportProcessor(exporter, selectionTag)));
                },
                expectedDistroTraceExporter: false);
            VerifyTraceExportResults(result, ["included"]);
        }

        private static async Task<TraceExportScenarioResult> RunTraceExportScenarioAsync(
            Action<OpenTelemetryBuilder> configure,
            bool expectedDistroTraceExporter,
            bool expectedManualTraceExporter = false)
        {
            var telemetryItems = new List<Exporter.Models.TelemetryItem>();
            // Capture telemetry in memory instead of sending it to Azure.
            Exporter.Internals.TransmitterFactory.Instance.Set(
                TestConnectionString,
                new Exporter.Tests.CommonTestFramework.MockTransmitter(telemetryItems));

            var sourceName = "TraceExportSwitchTest";
            var meterName = "TraceExportSwitchTest.Meter";
            var serviceName = "custom-trace-export-service";
            var serviceCollection = new ServiceCollection();
            OpenTelemetryBuilder builder = serviceCollection.AddOpenTelemetry();
            configure(builder);
            builder.WithTracing(tracing => tracing.AddSource(sourceName))
                .WithMetrics(metrics => metrics.AddMeter(meterName))
                .ConfigureResource(resource => resource.AddService(serviceName));

            // Listen before provider startup so standard metrics and performance counters are observed.
            using var measurements = new DistroMeasurementListener(serviceName);
            using var meter = new Meter(meterName);
            Counter<long> counter = meter.CreateCounter<long>("custom-counter");
            using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);

            // Check which distro processors and exporters were registered before creating activities.
            EvaluationHelper.EvaluateTracerProvider(
                serviceProvider: serviceProvider,
                expectedLiveMetricsProcessor: false,
                expectedProfilingSessionTraceProcessor: true,
                hasInstrumentations: true,
                expectedAzureMonitorTraceExporter: expectedDistroTraceExporter || expectedManualTraceExporter,
                expectedRateLimitedSampler: false,
                expectedDistroTraceExporter: expectedDistroTraceExporter);
            EvaluationHelper.EvaluateMeterProvider(serviceProvider);
            EvaluationHelper.EvaluateLoggerProvider(serviceProvider);

            // Create activities for trace processing, tagging them for the selecting processor.
            var droppedName = "dropped";
            var selectedName = "included";
            var selectionTag = "selected";
            var activityContexts = new Dictionary<string, ActivityContext>();
            int firstDependencyMeasurements;
            using (var activitySource = new ActivitySource(sourceName))
            {
                using (Activity? droppedActivity = activitySource.StartActivity(droppedName, ActivityKind.Internal))
                {
                    Assert.NotNull(droppedActivity);
                    activityContexts.Add(droppedName, droppedActivity.Context);
                    droppedActivity.SetTag(selectionTag, false);
                    droppedActivity.SetStatus(ActivityStatusCode.Error);
                }
                firstDependencyMeasurements = measurements.DependencyMeasurements;

                using (Activity? selectedActivity = activitySource.StartActivity(selectedName, ActivityKind.Internal))
                {
                    Assert.NotNull(selectedActivity);
                    activityContexts.Add(selectedName, selectedActivity.Context);
                    selectedActivity.SetTag(selectionTag, true);
                }
            }

            // Record an application metric and log to verify their separate export paths.
            counter.Add(100);
            serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(sourceName).LogWarning("custom log");
            Assert.True(serviceProvider.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(serviceProvider.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(serviceProvider.GetRequiredService<LoggerProvider>().ForceFlush());
            // Collect observable performance counter measurements from the test listener.
            measurements.RecordObservableInstruments();

            lock (telemetryItems)
            {
                return new TraceExportScenarioResult([.. telemetryItems], activityContexts, firstDependencyMeasurements,
                    measurements.DependencyMeasurements, measurements.PerformanceMeasurements, serviceName);
            }
        }

        private static void VerifyTraceExportResults(
            TraceExportScenarioResult result,
            string[] expectedTraceNames)
        {
            // Each activity contributes to standard metrics, including one omitted by the custom processor.
            Assert.Equal(1, result.FirstDependencyMeasurements);
            Assert.Equal(2, result.DependencyMeasurements);
            Assert.True(result.PerformanceMeasurements > 0);

            // Check counts and names to detect unwanted or duplicate traces.
            Exporter.Models.TelemetryItem[] exportedTraces = result.TelemetryItems.Where(item => item.Name == "RemoteDependency").ToArray();
            string[] traceNames = exportedTraces.Select(item => Assert.IsType<Exporter.Models.RemoteDependencyData>(item.Data.BaseData).Name)
                .OrderBy(name => name).ToArray();
            Assert.Equal(expectedTraceNames.Length, exportedTraces.Length);
            Assert.Equal(expectedTraceNames, traceNames);
            Assert.All(exportedTraces, trace =>
            {
                Exporter.Models.RemoteDependencyData data = Assert.IsType<Exporter.Models.RemoteDependencyData>(trace.Data.BaseData);
                ActivityContext context = result.ActivityContexts[data.Name!];
                Assert.Equal(context.SpanId.ToHexString(), data.Id);
                Assert.Equal("InProc", data.Type);
                Assert.Equal(data.Name != "dropped", data.Success);
                Assert.Equal(context.TraceId.ToHexString(), trace.Tags["ai.operation.id"]);
                Assert.Equal(result.ServiceName, trace.Tags["ai.cloud.role"]);
                Assert.Null(trace.SampleRate);
            });
            // Verify the regular metric and log were each exported once.
            Exporter.Models.MetricDataPoint metric = Assert.Single(result.TelemetryItems.Select(item => item.Data.BaseData).OfType<Exporter.Models.MetricsData>()
                .SelectMany(data => data.Metrics).Where(point => point.Name == "custom-counter"));
            Assert.Equal(100, metric.Value);
            Assert.Single(result.TelemetryItems.Select(item => item.Data.BaseData).OfType<Exporter.Models.MessageData>()
                .Where(data => data.Message == "custom log"));
        }

        [Theory]
        [InlineData(true, true, 2)]
        [InlineData(true, false, 2)]
        [InlineData(false, true, 1)]
        [InlineData(false, false, 1)]
        public async Task VerifyManualExporterOptionDoesNotDisableExplicitlyRegisteredExporter(bool enableDirectExport, bool enableManualExporterOption, int expectedTraceCount)
        {
            var telemetryItems = new List<Exporter.Models.TelemetryItem>();
            // Capture telemetry in memory instead of sending it to Azure.
            Exporter.Internals.TransmitterFactory.Instance.Set(
                TestConnectionString,
                new Exporter.Tests.CommonTestFramework.MockTransmitter(telemetryItems));

            // The manual exporter's option does not control its explicit processor registration.
            var exporter = new AzureMonitorTraceExporter(new AzureMonitorExporterOptions
            {
                ConnectionString = TestConnectionString,
                DisableOfflineStorage = true,
                EnableTraceExport = enableManualExporterOption
            });
            var sourceName = "ManualExporterOptionTest";
            var services = new ServiceCollection();
            services.AddOpenTelemetry()
                .UseAzureMonitor(options =>
                {
                    options.ConnectionString = TestConnectionString;
                    options.DisableOfflineStorage = true;
                    options.EnableLiveMetrics = false;
                    options.EnableTraceExport = enableDirectExport;
                    options.SamplingRatio = 1.0F;
                    options.TracesPerSecond = null;
                })
                .WithTracing(builder => builder.AddSource(sourceName).AddProcessor(new BatchActivityExportProcessor(exporter)));

            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);
            var activityName = "manual-export-test";
            ActivityContext activityContext;
            using (var source = new ActivitySource(sourceName))
            using (Activity? activity = source.StartActivity(activityName, ActivityKind.Internal))
            {
                Assert.NotNull(activity);
                activityContext = activity.Context;
            }

            // Count dependency trace records for this activity, not metric telemetry.
            Assert.True(serviceProvider.GetRequiredService<TracerProvider>().ForceFlush());
            lock (telemetryItems)
            {
                Exporter.Models.TelemetryItem[] traces = telemetryItems.Where(item => item.Data.BaseData is Exporter.Models.RemoteDependencyData data
                    && data.Name == activityName).ToArray();
                Assert.Equal(expectedTraceCount, traces.Length);
                Assert.All(traces, trace =>
                {
                    Assert.Equal("RemoteDependencyData", trace.Data.BaseType);
                    Assert.Equal(activityContext.SpanId.ToHexString(), Assert.IsType<Exporter.Models.RemoteDependencyData>(trace.Data.BaseData).Id);
                    Assert.Equal(activityContext.TraceId.ToHexString(), trace.Tags["ai.operation.id"]);
                });
            }
        }

        [Fact]
        public async Task VerifyRecordOnlyActivityProducesStandardMetricWithManualTraceExporter()
        {
            var telemetryItems = new List<Exporter.Models.TelemetryItem>();
            // Capture telemetry in memory instead of sending it to Azure.
            Exporter.Internals.TransmitterFactory.Instance.Set(
                TestConnectionString,
                new Exporter.Tests.CommonTestFramework.MockTransmitter(telemetryItems));

            // Register an exporter independently of the direct exporter disabled below.
            var exporter = new AzureMonitorTraceExporter(new AzureMonitorExporterOptions
            {
                ConnectionString = TestConnectionString,
                DisableOfflineStorage = true
            });
            var sourceName = "HeadSamplingWithManualExporter";
            var serviceName = "record-only-metric-test";
            var services = new ServiceCollection();
            services.AddOpenTelemetry()
                .UseAzureMonitor(options =>
                {
                    options.ConnectionString = TestConnectionString;
                    options.DisableOfflineStorage = true;
                    options.EnableLiveMetrics = false;
                    options.EnableTraceExport = false;
                    // Use 0% head sampling so activities are recorded but not marked for trace export.
                    // Clear the default rate limit so it does not override the sampling ratio.
                    options.SamplingRatio = 0.0F;
                    options.TracesPerSecond = null;
                })
                // Attach a batch processor and exporter similar to the disabled automatic trace export path.
                .WithTracing(builder => builder.AddSource(sourceName).AddProcessor(new BatchActivityExportProcessor(exporter)))
                .ConfigureResource(resource => resource.AddService(serviceName));

            using var measurements = new DistroMeasurementListener(serviceName);
            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);

            // The 0% head sampler records the activity but does not mark it for trace export.
            using (var source = new ActivitySource(sourceName))
            using (Activity? activity = source.StartActivity("TestActivity", ActivityKind.Internal))
            {
                Assert.NotNull(activity);
                Assert.True(activity.IsAllDataRequested);
                Assert.False(activity.Recorded);
            }

            // Check that standard metrics observe the activity and the batch exporter omits it.
            Assert.Equal(1, measurements.DependencyMeasurements);
            Assert.True(serviceProvider.GetRequiredService<TracerProvider>().ForceFlush());
            lock (telemetryItems)
            {
                Assert.DoesNotContain(telemetryItems, item => item.Name == "RemoteDependency");
            }
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task VerifySamplingOptions(bool isRateLimitedSampler, bool useExporter)
        {
            var serviceCollection = new ServiceCollection();
            if (useExporter)
            {
                serviceCollection.AddOpenTelemetry()
                .UseAzureMonitorExporter(options =>
                {
                    options.ConnectionString = TestConnectionString;
                    options.TracesPerSecond = isRateLimitedSampler ? 10 : null;
                });
            }
            else // use distro
            {
                serviceCollection.AddOpenTelemetry()
                .UseAzureMonitor(options => {
                    options.ConnectionString = TestConnectionString;
                    options.TracesPerSecond = isRateLimitedSampler ? 10 : null;
                });
            }

            using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);

            EvaluationHelper.EvaluateTracerProviderSampler(serviceProvider, isRateLimitedSampler);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task VerifyUseAzureMonitorExporter(bool enableLiveMetrics, bool enableTraceExport)
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddOpenTelemetry()
                .UseAzureMonitorExporter(options => {
                    options.ConnectionString = TestConnectionString;
                    options.EnableLiveMetrics = enableLiveMetrics;
                    options.EnableTraceExport = enableTraceExport;
                });

            using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);

            EvaluationHelper.EvaluateTracerProvider(
                serviceProvider: serviceProvider,
                expectedLiveMetricsProcessor: enableLiveMetrics,
                expectedProfilingSessionTraceProcessor: false,
                hasInstrumentations: false,
                expectedAzureMonitorTraceExporter: enableTraceExport);

            EvaluationHelper.EvaluateMeterProvider(serviceProvider);

            EvaluationHelper.EvaluateLoggerProvider(serviceProvider, enableLiveMetrics);
        }

        [Theory]
        [InlineData(true, 1)]
        [InlineData(false, 0)]
        public async Task VerifyUseAzureMonitorExporterTraceExportSwitch(bool enableTraceExport, int expectedTraceCount)
        {
            var connectionString = "InstrumentationKey=unitTest-exporter-trace-switch";
            var telemetryItems = new List<Exporter.Models.TelemetryItem>();
            // Capture telemetry in memory instead of sending it to Azure.
            Exporter.Internals.TransmitterFactory.Instance.Set(
                connectionString,
                new Exporter.Tests.CommonTestFramework.MockTransmitter(telemetryItems));

            var sourceName = "ExporterTraceSwitchTest";
            var services = new ServiceCollection();
            services.AddOpenTelemetry()
                .UseAzureMonitorExporter(options =>
                {
                    options.ConnectionString = connectionString;
                    options.DisableOfflineStorage = true;
                    options.EnableLiveMetrics = false;
                    options.EnableTraceExport = enableTraceExport;
                    options.SamplingRatio = 1.0F;
                    options.TracesPerSecond = null;
                })
                .WithTracing(builder => builder.AddSource(sourceName));

            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            await StartHostedServicesAsync(serviceProvider);
            var activityName = "exporter-trace-switch-test";
            ActivityContext activityContext;
            using (var source = new ActivitySource(sourceName))
            using (Activity? activity = source.StartActivity(activityName, ActivityKind.Internal))
            {
                Assert.NotNull(activity);
                activityContext = activity.Context;
            }

            // Count trace records for this activity, not standard metric telemetry.
            Assert.True(serviceProvider.GetRequiredService<TracerProvider>().ForceFlush());
            lock (telemetryItems)
            {
                Exporter.Models.TelemetryItem[] traces = telemetryItems.Where(item => item.Data.BaseData is Exporter.Models.RemoteDependencyData data
                    && data.Name == activityName).ToArray();
                Assert.Equal(expectedTraceCount, traces.Length);
                Assert.All(traces, trace =>
                {
                    Assert.Equal(activityContext.SpanId.ToHexString(), Assert.IsType<Exporter.Models.RemoteDependencyData>(trace.Data.BaseData).Id);
                    Assert.Equal(activityContext.TraceId.ToHexString(), trace.Tags["ai.operation.id"]);
                });
            }
        }

        private static async Task StartHostedServicesAsync(ServiceProvider serviceProvider)
        {
            var hostedServices = serviceProvider.GetServices<IHostedService>();
            foreach (var hostedService in hostedServices)
            {
                await hostedService.StartAsync(CancellationToken.None);
            }
        }

        private class EvaluationHelper()
        {
            private class TracerProviderVariables
            {
                public bool foundProfilingSessionTraceProcessor;
                public bool foundAzureMonitorTraceExporter;
                public bool foundDistroTraceExporter;
                public bool foundLiveMetricsProcessor;
                public bool foundStandardMetricsExtractionProcessor;
                public bool foundMainAgentAttributionSpanProcessor;
            }

            public static void EvaluateTracerProvider(IServiceProvider serviceProvider, bool expectedLiveMetricsProcessor, bool expectedProfilingSessionTraceProcessor, bool hasInstrumentations, bool expectedAzureMonitorTraceExporter = true, bool expectedRateLimitedSampler = true, bool? expectedDistroTraceExporter = null)
            {
                var tracerProvider = serviceProvider.GetRequiredService<TracerProvider>();
                Assert.NotNull(tracerProvider);

                // Get TracerProviderSdk
                var tracerProviderSdkType = tracerProvider.GetType();
                var processorProperty = tracerProviderSdkType.GetProperty("Processor", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(processorProperty);

                var processor = processorProperty.GetValue(tracerProvider);
                Assert.NotNull(processor);

                // Start walking the CompositeProcessor
                var variables = new TracerProviderVariables();
                WalkTracerCompositeProcessor(processor, variables);
                Assert.Equal(expectedLiveMetricsProcessor, variables.foundLiveMetricsProcessor);
                Assert.True(variables.foundStandardMetricsExtractionProcessor);
                Assert.Equal(expectedAzureMonitorTraceExporter, variables.foundAzureMonitorTraceExporter);
                if (expectedDistroTraceExporter.HasValue)
                    Assert.Equal(expectedDistroTraceExporter.Value, variables.foundDistroTraceExporter);
                Assert.Equal(expectedProfilingSessionTraceProcessor, variables.foundProfilingSessionTraceProcessor);
                Assert.True(variables.foundMainAgentAttributionSpanProcessor);

                // Validate Sampler
                // The default TracesPerSecond is 5.0, so we expect RateLimitedSampler by default
                EvaluationHelper.EvaluateTracerProviderSampler(serviceProvider, expectedRateLimitedSampler);

                // Validate Instrumentations
                var instrumentationsProperty = tracerProvider.GetType().GetProperty("Instrumentations", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(instrumentationsProperty);

                var instrumentations = instrumentationsProperty.GetValue(tracerProvider) as IEnumerable<object>;
                Assert.NotNull(instrumentations);

                if (hasInstrumentations)
                {
                    var instrumentationTypes = instrumentations.Select(i => i.GetType().Name).ToList();
                    Assert.Contains("SqlClientInstrumentation", instrumentationTypes);
                    Assert.Contains("AspNetCoreInstrumentation", instrumentationTypes);
#if NET
                    Assert.Contains("HttpClientInstrumentation", instrumentationTypes);

                    Assert.Equal(3, instrumentations.Count());
#else
                    Assert.Equal(2, instrumentations.Count());
#endif
                }
                else
                {
                    Assert.Empty(instrumentations);
                }
            }

            public static void EvaluateTracerProviderSampler(IServiceProvider serviceProvider, bool isExpectedSamplerRateLimited)
            {
                var tracerProvider = serviceProvider.GetRequiredService<TracerProvider>();
                Assert.NotNull(tracerProvider);

                // Get TracerProviderSdk
                var tracerProviderSdkType = tracerProvider.GetType();

                 // Validate Sampler
                var samplerProperty = tracerProviderSdkType.GetProperty("Sampler", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(samplerProperty);
                var sampler = samplerProperty.GetValue(tracerProvider);
                Assert.NotNull(sampler);
                Assert.Equal(isExpectedSamplerRateLimited ? nameof(Exporter.Internals.RateLimitedSampler) : nameof(Exporter.Internals.ApplicationInsightsSampler), sampler.GetType().Name);
            }

            public static void EvaluateMeterProvider(IServiceProvider serviceProvider)
            {
                var meterProvider = serviceProvider.GetRequiredService<MeterProvider>();
                Assert.NotNull(meterProvider);

                // Get the Reader property (private) from MeterProviderSdk
                var readerProperty = meterProvider.GetType().GetProperty("Reader", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(readerProperty);

                var reader = readerProperty.GetValue(meterProvider);
                Assert.NotNull(reader);

                // Get the Exporter property (private) from PeriodicExportingMetricReader
                var exporterProperty = reader.GetType().GetProperty("Exporter", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(exporterProperty);

                var exporter = exporterProperty.GetValue(reader);
                Assert.NotNull(exporter);

                // Assert Exporter is of type AzureMonitorMetricExporter
                Assert.Equal(nameof(AzureMonitorMetricExporter), exporter.GetType().Name);
            }

            public static void EvaluateLoggerProvider(IServiceProvider serviceProvider, bool liveMetricsEnabled = false)
            {
                var loggerProvider = serviceProvider.GetService<LoggerProvider>();
                Assert.NotNull(loggerProvider);

                var processorProperty = loggerProvider.GetType().GetProperty("Processor", BindingFlags.Public | BindingFlags.Instance);
                Assert.NotNull(processorProperty);

                var processor = processorProperty.GetValue(loggerProvider);
                Assert.NotNull(processor);

                // Walk the processor chain to find expected processors.
                bool foundMainAgentAttributionLogProcessor = false;
                bool foundLiveMetricsLogProcessor = false;
                bool foundAzureMonitorLogExporter = false;

                WalkLogProcessorChain(processor, ref foundMainAgentAttributionLogProcessor, ref foundLiveMetricsLogProcessor, ref foundAzureMonitorLogExporter);

                Assert.True(foundMainAgentAttributionLogProcessor, "MainAgentAttributionLogProcessor not found");
                Assert.True(foundAzureMonitorLogExporter, "AzureMonitorLogExporter not found");
                Assert.Equal(liveMetricsEnabled, foundLiveMetricsLogProcessor);
            }

            private static void WalkLogProcessorChain(object processor, ref bool foundMainAgent, ref bool foundLiveMetrics, ref bool foundExporter)
            {
                var processorType = processor.GetType();

                if (processorType.Name.Contains("MainAgentAttributionLogProcessor"))
                {
                    foundMainAgent = true;
                    return;
                }
                else if (processorType.Name.Contains(nameof(LiveMetrics.LiveMetricsLogProcessor)))
                {
                    foundLiveMetrics = true;
                    return;
                }
                else if (processorType.Name.Contains("CompositeProcessor"))
                {
                    // Walk the linked list inside the CompositeProcessor
                    var headField = processorType.GetField("Head", BindingFlags.NonPublic | BindingFlags.Instance);
                    Assert.NotNull(headField);
                    var currentNode = headField.GetValue(processor);

                    while (currentNode != null)
                    {
                        var valueField = currentNode.GetType().GetField("Value", BindingFlags.Public | BindingFlags.Instance);
                        var nextProperty = currentNode.GetType().GetProperty("Next", BindingFlags.Public | BindingFlags.Instance);

                        var childProcessor = valueField!.GetValue(currentNode);
                        if (childProcessor != null)
                        {
                            WalkLogProcessorChain(childProcessor, ref foundMainAgent, ref foundLiveMetrics, ref foundExporter);
                        }

                        currentNode = nextProperty!.GetValue(currentNode);
                    }

                    return;
                }

                // Check if this processor wraps an exporter
                var exporterProperty = processorType.GetProperty("Exporter", BindingFlags.NonPublic | BindingFlags.Instance);
                if (exporterProperty != null)
                {
                    var exporter = exporterProperty.GetValue(processor);
                    if (exporter != null && exporter.GetType().Name.Contains(nameof(AzureMonitorLogExporter)))
                    {
                        foundExporter = true;
                    }
                }
            }

            private static void WalkTracerCompositeProcessor(object compositeProcessor, TracerProviderVariables variables)
            {
                var compositeProcessorType = compositeProcessor.GetType();

                var headField = compositeProcessorType.GetField("Head", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(headField);

                var currentNode = headField.GetValue(compositeProcessor);
                Assert.NotNull(currentNode);

                var nodeType = currentNode.GetType();
                var valueField = nodeType.GetField("Value", BindingFlags.Public | BindingFlags.Instance);
                var nextProperty = nodeType.GetProperty("Next", BindingFlags.Public | BindingFlags.Instance);

                while (currentNode != null)
                {
                    var processorValue = valueField!.GetValue(currentNode);
                    if (processorValue != null)
                    {
                        var processorType = processorValue.GetType();

                        if (processorType.Name.Contains(nameof(Internals.Profiling.ProfilingSessionTraceProcessor)))
                        {
                            variables.foundProfilingSessionTraceProcessor = true;
                        }
                        else if (processorType.Name.Contains("MainAgentAttributionSpanProcessor"))
                        {
                            variables.foundMainAgentAttributionSpanProcessor = true;
                        }
                        else if (processorType.Name.Contains(nameof(LiveMetrics.LiveMetricsActivityProcessor)))
                        {
                            variables.foundLiveMetricsProcessor = true;
                        }
                        else if (processorType.Name.Contains(nameof(Exporter.Internals.StandardMetricsExtractionProcessor)))
                        {
                            variables.foundStandardMetricsExtractionProcessor = true;
                        }
                        else if (processorType.Name.Contains("BatchActivityExportProcessor"))
                        {
                            var exporterField = processorType.GetField("exporter", BindingFlags.NonPublic | BindingFlags.Instance);
                            Assert.NotNull(exporterField);

                            var exporter = exporterField.GetValue(processorValue);
                            Assert.NotNull(exporter);

                            if (exporter is AzureMonitorTraceExporter)
                            {
                                variables.foundAzureMonitorTraceExporter = true;
                                if (processorType.Name == nameof(Exporter.Internals.AzureMonitorBatchActivityExportProcessor))
                                    variables.foundDistroTraceExporter = true;
                            }
                        }
                        else if (processorType.Name.Contains("CompositeProcessor"))
                        {
                            // Recursive step: walk inner CompositeProcessor
                            WalkTracerCompositeProcessor(processorValue, variables);
                        }
                    }

                    currentNode = nextProperty!.GetValue(currentNode);
                }
            }
        }

        private sealed class TraceExportScenarioResult(
            Exporter.Models.TelemetryItem[] telemetryItems, Dictionary<string, ActivityContext> activityContexts,
            int firstDependencyMeasurements, int dependencyMeasurements, int performanceMeasurements, string serviceName)
        {
            public Exporter.Models.TelemetryItem[] TelemetryItems { get; } = telemetryItems;
            public Dictionary<string, ActivityContext> ActivityContexts { get; } = activityContexts;
            public int FirstDependencyMeasurements { get; } = firstDependencyMeasurements;
            public int DependencyMeasurements { get; } = dependencyMeasurements;
            public int PerformanceMeasurements { get; } = performanceMeasurements;
            public string ServiceName { get; } = serviceName;
        }

        private sealed class DistroMeasurementListener : IDisposable
        {
            private readonly MeterListener _listener;
            private int _dependencyMeasurements;
            private int _performanceMeasurements;

            public DistroMeasurementListener(string serviceName)
            {
                _listener = new()
                {
                    InstrumentPublished = (instrument, listener) =>
                    {
                        if (instrument.Meter.Name == Exporter.Internals.StandardMetricConstants.StandardMetricMeterName ||
                            instrument.Meter.Name == Exporter.Internals.PerfCounterConstants.PerfCounterMeterName)
                            listener.EnableMeasurementEvents(instrument);
                    }
                };
                _listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) =>
                {
                    if (instrument.Name == Exporter.Internals.StandardMetricConstants.DependencyDurationInstrumentName)
                    {
                        foreach (var tag in tags)
                        {
                            if (tag.Key == Exporter.Internals.StandardMetricConstants.CloudRoleNameKey && Equals(tag.Value, serviceName))
                            {
                                Interlocked.Increment(ref _dependencyMeasurements);
                            }
                        }
                    }
                });
                _listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) =>
                {
                    if (instrument.Name == Exporter.Internals.PerfCounterConstants.ProcessPrivateBytesInstrumentationName)
                    {
                        Interlocked.Increment(ref _performanceMeasurements);
                    }
                });
                _listener.Start();
            }

            public int DependencyMeasurements => Volatile.Read(ref _dependencyMeasurements);

            public int PerformanceMeasurements => Volatile.Read(ref _performanceMeasurements);

            public void RecordObservableInstruments() => _listener.RecordObservableInstruments();

            public void Dispose() => _listener.Dispose();
        }

        private class SelectedActivityExportProcessor(AzureMonitorTraceExporter exporter, string selectionTag)
            : BatchActivityExportProcessor(exporter)
        {
            public override void OnEnd(Activity activity)
            {
                // Forward only activities marked for export by this test.
                if (activity.GetTagItem(selectionTag) is true)
                {
                    base.OnEnd(activity);
                }
            }
        }
    }
}
