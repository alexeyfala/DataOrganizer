// The guards share nothing that changes, so their fixtures run at the same time.
[assembly: Parallelizable(ParallelScope.Fixtures)]
