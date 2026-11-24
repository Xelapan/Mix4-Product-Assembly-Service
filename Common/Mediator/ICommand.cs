using MediatR;

namespace mix4_product_assembly_service.Common.Mediator;

public interface ICommand<out T> : IRequest<T>;
public interface ICommand : ICommand<Unit>;
