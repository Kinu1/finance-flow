using FluentValidation;
using FinanceFlow.Application.Abstractions;
using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Entities;
using FinanceFlow.Domain.Enums;
using Mapster;
using MediatR;

namespace FinanceFlow.Application.Features.Categories;

public sealed record GetCategoriesQuery(TransactionType? Type, int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedResponse<CategoryDto>>>;

public sealed record GetCategoryByIdQuery(Guid Id) : IRequest<Result<CategoryDto>>;

public sealed record CreateCategoryCommand(string Name, TransactionType Type, string? Description)
    : IRequest<Result<CategoryDto>>;

public sealed record UpdateCategoryCommand(Guid Id, string Name, TransactionType Type, string? Description)
    : IRequest<Result<CategoryDto>>;

public sealed record DeleteCategoryCommand(Guid Id) : IRequest<Result>;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Description).MaximumLength(500);
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Description).MaximumLength(500);
    }
}

public sealed class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, Result<PagedResponse<CategoryDto>>>
{
    private readonly ICategoryRepository _categories;

    public GetCategoriesQueryHandler(ICategoryRepository categories)
    {
        _categories = categories;
    }

    public async Task<Result<PagedResponse<CategoryDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await _categories.ListAsync(cancellationToken);
        var filtered = categories
            .Where(category => !request.Type.HasValue || category.Type == request.Type)
            .OrderBy(category => category.Name)
            .Select(category => category.Adapt<CategoryDto>());

        return Result<PagedResponse<CategoryDto>>.Success(PagedResponse<CategoryDto>.Create(filtered, request.Page, request.PageSize));
    }
}

public sealed class GetCategoryByIdQueryHandler : IRequestHandler<GetCategoryByIdQuery, Result<CategoryDto>>
{
    private readonly ICategoryRepository _categories;

    public GetCategoryByIdQueryHandler(ICategoryRepository categories)
    {
        _categories = categories;
    }

    public async Task<Result<CategoryDto>> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(request.Id, cancellationToken);
        return category is null
            ? Result<CategoryDto>.Failure("categories.not_found", "Category was not found.")
            : Result<CategoryDto>.Success(category.Adapt<CategoryDto>());
    }
}

public sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    private readonly ICategoryRepository _categories;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCategoryCommandHandler(ICategoryRepository categories, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CategoryDto>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (await _categories.ExistsByNameAsync(request.Name, null, cancellationToken))
        {
            return Result<CategoryDto>.Failure("categories.duplicate_name", "A category with this name already exists.");
        }

        var category = new Category(request.Name, request.Type, request.Description);
        _categories.Add(category);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "CREATE", nameof(Category), category.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CategoryDto>.Success(category.Adapt<CategoryDto>());
    }
}

public sealed class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, Result<CategoryDto>>
{
    private readonly ICategoryRepository _categories;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCategoryCommandHandler(ICategoryRepository categories, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CategoryDto>> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result<CategoryDto>.Failure("categories.not_found", "Category was not found.");
        }

        if (await _categories.ExistsByNameAsync(request.Name, request.Id, cancellationToken))
        {
            return Result<CategoryDto>.Failure("categories.duplicate_name", "A category with this name already exists.");
        }

        category.Update(request.Name, request.Type, request.Description);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "UPDATE", nameof(Category), category.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CategoryDto>.Success(category.Adapt<CategoryDto>());
    }
}

public sealed class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, Result>
{
    private readonly ICategoryRepository _categories;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCategoryCommandHandler(ICategoryRepository categories, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result.Failure("categories.not_found", "Category was not found.");
        }

        category.MarkDeleted(_currentUser.UserId);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "DELETE", nameof(Category), category.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
