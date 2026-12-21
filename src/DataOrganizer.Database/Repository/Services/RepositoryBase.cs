using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Database.Repository.Services;

/// <summary>
/// Base repository for entities.
/// </summary>
internal abstract class RepositoryBase<T> where T : class
{
	#region Data
	/// <inheritdoc cref="DbContext" />
	private readonly DbContext _context;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="RepositoryBase{T}" /> class.
	/// </summary>
	protected RepositoryBase(DbContext context) => _context = context;
	#endregion

	#region Methods
	/// <summary>
	/// Starts tracking <paramref name="entity" /> as added; the next save writes it.
	/// </summary>
	/// <remarks>
	/// Synchronous on purpose: EF Core makes an add asynchronous only for value generators that query the database, and
	/// the keys here are <see cref="Guid" /> values made in memory.
	/// </remarks>
	public void Add(T entity)
	{
		_context
			.Set<T>()
			.Add(entity);
	}

	/// <summary>
	/// Starts tracking <paramref name="entities" /> as added; the next save writes them.
	/// </summary>
	/// <remarks>
	/// Synchronous for the reason given at <see cref="Add" />.
	/// </remarks>
	public void AddRange(IEnumerable<T> entities)
	{
		_context
			.Set<T>()
			.AddRange(entities);
	}

	/// <inheritdoc cref="EntityFrameworkQueryableExtensions.AnyAsync{TSource}(IQueryable{TSource},Expression{Func{TSource,bool}},CancellationToken)" />
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	public Task<bool> ExistsAsync(Expression<Func<T, bool>> condition)
	{
		return _context
			.Set<T>()
			.AsNoTracking()
			.AnyAsync(condition);
	}

	/// <inheritdoc cref="EntityFrameworkQueryableExtensions.CountAsync{TSource}(IQueryable{TSource},Expression{Func{TSource,bool}},CancellationToken)" />
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	protected Task<int> CountAsync(Expression<Func<T, bool>> condition, CancellationToken token)
	{
		return _context
			.Set<T>()
			.AsNoTracking()
			.CountAsync(condition, token);
	}

	/// <summary>
	/// Updates the specified properties of entities matching <paramref name="condition" />.
	/// </summary>
	/// <param name="condition">Filter for affected rows.</param>
	/// <param name="setters">Property setters, e.g. <c>b =&gt; b.SetProperty(x =&gt; x.Foo, value)</c>.</param>
	/// <param name="token">Cancellation token.</param>
	/// <returns>The number of rows affected.</returns>
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	protected Task<int> ExecuteUpdateAsync(
		Expression<Func<T, bool>> condition,
		Action<UpdateSettersBuilder<T>>[] setters,
		CancellationToken token)
	{
		if (setters.Length == 0)
		{
			return Task.FromResult(0);
		}

		return _context
			.Set<T>()
			.Where(condition)
			.ExecuteUpdateAsync(builder =>
			{
				foreach (Action<UpdateSettersBuilder<T>> setter in setters)
				{
					setter(builder);
				}
			}, token);
	}

	/// <summary>
	/// Searches for all <typeparamref name="T" /> entities in the database.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	protected IQueryable<T> FindAll()
	{
		return _context
			.Set<T>()
			.AsNoTracking();
	}

	/// <summary>
	/// Searches for a <typeparamref name="T" /> entity in the database according to a specific condition.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	protected IQueryable<T> FindBy(Expression<Func<T, bool>> condition)
	{
		return _context
			.Set<T>()
			.Where(condition)
			.AsNoTracking();
	}

	/// <summary>
	/// Removes entities from the database that meet the condition.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "A thin wrapper over EF Core")]
	protected Task<int> RemoveRangeByAsync(Expression<Func<T, bool>> condition, CancellationToken token)
	{
		return _context
			.Set<T>()
			.Where(condition)
			.ExecuteDeleteAsync(token);
	}
	#endregion
}
