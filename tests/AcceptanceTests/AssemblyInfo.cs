using Xunit;

// Shared in-memory EF databases + cookie auth; keep scenarios sequential like FunctionalTests.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
