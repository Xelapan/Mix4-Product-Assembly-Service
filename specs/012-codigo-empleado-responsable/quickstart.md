# Quickstart: validar el código de empleado

1. Crear un borrador, guardar su responsable con un código de empleado de alta (`PUT /pos/{id}/responsable`) y ver su nombre en `GET /pos/{id}`.
2. Aplicar sin enviar código: se aplica con el guardado. Aplicar con otro código válido: lo reemplaza.
3. Quitar el responsable (código vacío) y aplicar sin código: 400, nada se escribe.
4. Probar un código inexistente, uno de tipo 10 y un DPI: 422 en todos.
5. Revisar que ni las respuestas, ni el ticket (`GET /pos/{id}/ticket`), ni las observaciones de los movimientos contengan el código.
6. `dotnet test` (Category!=Manual); cifras 90.27024 y 87.20401 intactas.
