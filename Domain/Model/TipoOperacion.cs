namespace mix4_product_assembly_service.Domain.Model;

public class TipoOperacion
{
    public int EnsambleIngreso { get; set; }
    public int EnsambleEgreso { get; set; }
    public int RecepcionProducto { get; set; }
    public int EntregaProducto { get; set; }
    public int TrasladoEgreso { get; set; } = 20;
    public int TrasladoIngreso { get; set; } = 19;
}
