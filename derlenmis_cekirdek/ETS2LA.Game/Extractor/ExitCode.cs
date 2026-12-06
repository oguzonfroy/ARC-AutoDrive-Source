namespace Extractor;

public enum ExitCode
{
	Success,
	PartialSuccess,
	AllFailed,
	NoInput,
	NotFound,
	PathFileNotFound,
	IncompatibleOptions,
	NoRoot,
	FailedToOpen
}
