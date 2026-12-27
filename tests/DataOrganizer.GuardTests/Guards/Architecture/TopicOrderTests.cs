using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the order of the topics inside each layer project.
/// </summary>
[Guard]
[TestFixture]
internal sealed class TopicOrderTests
{
	#region Data
	/// <summary>
	/// Path of the class that registers the services of a project, relative to its folder: it comes after every topic.
	/// </summary>
	private static readonly string RegistrationFilePath = Path.Combine("Extensions", "ServiceCollectionExtensions.cs");

	/// <summary>
	/// Each layer project with its topic folders in order: a topic may use only the topics listed before it, the files
	/// outside the topic folders come first, and the class that registers the services of the project comes last.
	/// </summary>
	private static readonly object[] TopicOrders =
	[
		new object[] { "DataOrganizer.Database", new[] { "Entities", "Repository" } },
		new object[] { "DataOrganizer.Documents", new[] { "TextProcessing", "DatasetRecords", "Editor", "FileContents", "Notepad", "Notes", "ContentSearch" } },
		new object[] { "DataOrganizer.Hierarchy", new[] { "Favorites", "FilteredLists", "MultipleSelection", "Storage" } },
		new object[] { "DataOrganizer.Infrastructure", new[] { "WindowContracts", "DialogContracts", "Notifications", "Diagnostics", "FileSystemOperations", "AppInstance", "Settings", "AppUpdates" } },
		new object[] { "DataOrganizer.Security", Array.Empty<string>() },
		new object[] { "DataOrganizer.Shared", new[] { "Threading" } },
		new object[] { "DataOrganizer.SystemIntegration", new[] { "Clipboard", "FileExecution", "GlobalHotkeys" } },
		new object[] { "DataOrganizer.Workflows", new[] { "AppLifecycle", "HierarchyExchange", "HierarchyScenarios", "SampleSeeding" } }
	];
	#endregion

	#region Methods
	/// <summary>
	/// Every topic folder of the project is listed, and every listed topic has its folder, so a new topic cannot stay
	/// outside the order.
	/// </summary>
	[TestCaseSource(nameof(TopicOrders))]
	public void Topic_Folders_Match_The_Order(string project, string[] topics)
	{
		// Act
		string[] folders = [.. EnumerateTopicFolders(LocateProject(project))];

		// Assert
		folders
			.Should()
			.BeEquivalentTo(topics);
	}

	/// <summary>
	/// No file of a topic has a <c>using</c> of a topic of the same project listed after its own.
	/// </summary>
	[TestCaseSource(nameof(TopicOrders))]
	public void Topics_Use_No_Topic_Listed_After_Them(string project, string[] topics)
	{
		// Arrange
		string root = LocateProject(project);

		Regex topicUsing = new($@"^using\s+(?:static\s+)?(?:\w+\s*=\s*)?{Regex.Escape(project)}\.(?<topic>\w+)", RegexOptions.Multiline);

		// Act
		string[] violations =
		[
			.. EnumerateCode(root)
				.SelectMany(file => topicUsing
					.Matches(File.ReadAllText(file))
					.Select(static x => x.Groups["topic"].Value)
					.Where(topic => Array.IndexOf(topics, topic) > GetPlace(
						root,
						file,
						topics))
					.Select(topic => $"{Path.GetRelativePath(root, file)} uses {topic}"))
		];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the C# files of a project folder, the build output left out.
	/// </summary>
	private static IEnumerable<string> EnumerateCode(string root)
	{
		return Directory
			.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
			.Where(path => !RepositoryFiles.IsBuildOutput(Path.GetRelativePath(root, path)));
	}

	/// <summary>
	/// Enumerates the names of the topic folders of a project folder: the top folders that hold code only in their
	/// subfolders.
	/// </summary>
	private static IEnumerable<string> EnumerateTopicFolders(string root)
	{
		return Directory
			.EnumerateDirectories(root)
			.Where(IsTopicFolder)
			.Select(static path => Path.GetFileName(path));
	}

	/// <summary>
	/// Gets the place of a file in the order of the topics of its project: the index of its topic, -1 outside the topic
	/// folders, and after every topic for the class that registers the services of the project.
	/// </summary>
	private static int GetPlace(
		string root,
		string file,
		string[] topics)
	{
		string path = Path.GetRelativePath(root, file);

		if (path == RegistrationFilePath)
		{
			return topics.Length;
		}

		return Array.IndexOf(topics, path.Split(Path.DirectorySeparatorChar)[0]);
	}

	/// <summary>
	/// Tells whether a top folder of a project is a topic: it holds no code itself but has code in its subfolders.
	/// </summary>
	private static bool IsTopicFolder(string path)
	{
		return !RepositoryFiles.IsBuildOutput(Path.GetFileName(path))
			&& !Directory.EnumerateFiles(path, "*.cs").Any()
			&& Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories).Any();
	}

	/// <summary>
	/// Locates the folder of a layer project.
	/// </summary>
	private static string LocateProject(string project)
	{
		return Path.Combine(RepositoryFiles.LocateRoot(), RepositoryFiles.SourceFolder, project);
	}

	#endregion
}
