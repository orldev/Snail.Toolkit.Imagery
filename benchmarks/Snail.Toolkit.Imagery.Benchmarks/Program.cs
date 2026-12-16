using BenchmarkDotNet.Running;
using Snail.Toolkit.Imagery.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(ClientBenchmarks).Assembly).Run(args);
