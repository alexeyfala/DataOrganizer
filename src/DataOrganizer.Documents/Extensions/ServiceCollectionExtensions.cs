using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.ContentSearch.Services;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Services;
using DataOrganizer.Documents.Notepad.Interfaces;
using DataOrganizer.Documents.Notepad.Services;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.Notes.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.Documents.Extensions;

/// <summary>
/// Registers services in the service container.
/// </summary>
public static class ServiceCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Registers the services of the <c>DataOrganizer.Documents</c> project.
	/// </summary>
	public static IServiceCollection AddDocumentsServices(this IServiceCollection services)
	{
		services.AddTransient<IContentSearcher, ContentSearcher>();
		services.AddTransient<IDocumentEncodingSwitcher, DocumentEncodingSwitcher>();
		services.AddTransient<IEditorStateStore, EditorStateStore>();
		services.AddTransient<IFileContentsOpener, FileContentsOpener>();
		services.AddTransient<IFileContentsReader, FileContentsReader>();
		services.AddTransient<IFileContentsWriter, FileContentsWriter>();
		services.AddTransient<IFilePreviewReader, FilePreviewReader>();
		services.AddTransient<IFileTextReader, FileTextReader>();
		services.AddTransient<IHiddenValueReader, HiddenValueReader>();
		services.AddTransient<IMatchOpener, MatchOpener>();
		services.AddTransient<INoteCipher, NoteCipher>();
		services.AddTransient<INoteEditor, NoteEditor>();
		services.AddTransient<INotepadFileFilter, NotepadFileNames>();
		services.AddTransient<INotepadFileList, NotepadTextFiles>();
		services.AddTransient<INotepadFileNames, NotepadFileNames>();
		services.AddTransient<INotepadSettingsStore, NotepadSettingsStore>();
		services.AddTransient<INotepadTextFiles, NotepadTextFiles>();
		services.AddTransient<INotepadTexts, NotepadTexts>();
		services.AddTransient<INoteReader, NoteReader>();
		services.AddTransient<IObjectSearcher, DatasetSearcher>();
		services.AddTransient<IObjectSearcher, NoteSearcher>();
		services.AddTransient<IObjectSearcher, TextFileSearcher>();
		services.AddTransient<ITypingPauseFactory, TypingPauseFactory>();
		services.AddTransient<IUnlockedContentsOpener, FileContentsReader>();
		services.AddTransient<IUnlockedFileTextReader, FileTextReader>();

		services.AddSingleton<IContentSearchRunner, ContentSearchRunner>();
		services.AddSingleton<IEditorSplitStore, EditorSplitStore>();
		services.AddSingleton<IEditorTargetRecorder>(static x => x.GetRequiredService<EditorTargetStore>());
		services.AddSingleton<IEditorTargets>(static x => x.GetRequiredService<EditorTargetStore>());
		services.AddSingleton<INotepadSessionState, NotepadSessionState>();

		services.AddSingleton<EditorTargetStore>();

		return services;
	}
	#endregion
}
