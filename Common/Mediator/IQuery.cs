using MediatR;

namespace mix4_product_assembly_service.Common.Mediator;

public interface IQuery<out T> : IRequest<T>;
