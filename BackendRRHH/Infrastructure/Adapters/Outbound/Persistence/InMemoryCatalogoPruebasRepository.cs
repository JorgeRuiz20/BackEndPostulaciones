using BackendRRHH.Application.DTOs;
using BackendRRHH.Application.Ports.Outbound;
using BackendRRHH.Domain.Entities;
using BackendRRHH.Domain.Enums;
using BackendRRHH.Domain.Services;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence;

public class InMemoryCatalogoPruebasRepository : ICatalogoPruebasRepository
{
    private readonly Dictionary<string, PruebaCatalogo> _catalogo = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryCatalogoPruebasRepository()
    {
        InicializarCatalogo();
    }

    public Task<List<PruebaCatalogo>> ObtenerTodasAsync()
    {
        return Task.FromResult(_catalogo.Values.ToList());
    }

    public Task<PruebaCatalogo?> ObtenerPorCodigoAsync(string codigo)
    {
        _catalogo.TryGetValue(codigo, out var prueba);
        return Task.FromResult(prueba);
    }

    private void InicializarCatalogo()
    {
        // 1. DOMINOS TIG-2
        var dominosItems = new List<ItemDominosTig>();
        for (int i = 1; i <= 50; i++)
        {
            int pagina = i switch
            {
                <= 7 => 2,
                <= 14 => 3,
                <= 20 => 4,
                <= 28 => 5,
                <= 36 => 6,
                <= 42 => 7,
                <= 45 => 8,
                _ => 9
            };

            dominosItems.Add(new ItemDominosTig
            {
                Numero = i,
                PaginaCuadernillo = pagina,
                ImagenUrl = $"/assets/pruebas/dominos/pagina_{pagina}.png"
            });
        }

        var dominosPrueba = new PruebaCatalogo
        {
            Codigo = "DOMINOS-TIG2",
            Titulo = "Prueba de Razonamiento Lógico (Dominós TIG-2)",
            Descripcion = "Test de inteligencia general y razonamiento lógico no verbal basado en 50 series secuenciales de dominó.",
            TipoPrueba = TipoPrueba.DominosTIG,
            MinutosSugeridos = 30,
            TotalItems = 50,
            Instrucciones = "En cada ejercicio observe el grupo de fichas de dominó dispuestas en orden lógico. Averigüe qué ficha corresponde al espacio en blanco con líneas discontinuas y marque el número de puntos de la parte superior (0 a 6) y de la parte inferior (0 a 6). El valor 0 representa la ficha en blanco sin puntos.",
            ContenidoEstructurado = dominosItems
        };

        // 2. TEST DISC - HIALPESA (28 Grupos de 4 palabras - factores auditados contra Test_DISC (1).xlsx)
        var gruposDisc = new List<GrupoDisc>
        {
            new() { Numero = 1, Palabras = [ new() { Palabra = "Entusiasta", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Rápido(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Lógico(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Apacible", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 2, Palabras = [ new() { Palabra = "Cauteloso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Decidido(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Receptivo(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Bondadoso(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 3, Palabras = [ new() { Palabra = "Amigable", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Preciso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Franco(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Tranquilo(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 4, Palabras = [ new() { Palabra = "Elocuente", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Controlado(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Tolerante", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Decisivo(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 5, Palabras = [ new() { Palabra = "Atrevido(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Concienzudo(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Comunicativo(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Moderado(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 6, Palabras = [ new() { Palabra = "Ameno(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Ingenioso(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Investigador(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Acepta Riesgos", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 7, Palabras = [ new() { Palabra = "Expresivo(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Cuidadoso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Dominante", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Sensible", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 8, Palabras = [ new() { Palabra = "Extrovertido(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Precavido(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Constante", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Impaciente", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 9, Palabras = [ new() { Palabra = "Discreto(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Complaciente", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Encantador(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Insistente", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 10, Palabras = [ new() { Palabra = "Valeroso(a)", Factor = "N", FactorMas = "N", FactorMenos = "D" }, new() { Palabra = "Anima a los demás", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Pacífico(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Perfeccionista", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 11, Palabras = [ new() { Palabra = "Reservado(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Atento(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Osado(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Alegre", Factor = "I", FactorMas = "I", FactorMenos = "I" } ] },
            new() { Numero = 12, Palabras = [ new() { Palabra = "Estimulante", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Gentil", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Perceptivo(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Independiente", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 13, Palabras = [ new() { Palabra = "Competitivo(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Considerado(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Alegre", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Sagaz", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 14, Palabras = [ new() { Palabra = "Meticuloso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Obediente", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Ideas Firmes", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Alentador(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" } ] },
            new() { Numero = 15, Palabras = [ new() { Palabra = "Popular", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Reflexivo(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Tenaz", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Calmado(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 16, Palabras = [ new() { Palabra = "Analítico(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Audaz", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Leal", Factor = "S", FactorMas = "S", FactorMenos = "N" }, new() { Palabra = "Promotor(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" } ] },
            new() { Numero = 17, Palabras = [ new() { Palabra = "Sociable", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Paciente", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Autosuficiente", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Certero(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 18, Palabras = [ new() { Palabra = "Adaptable", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Resuelto(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Prevenido(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Vivaz", Factor = "I", FactorMas = "I", FactorMenos = "I" } ] },
            new() { Numero = 19, Palabras = [ new() { Palabra = "Agresivo(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Impetuoso(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Amistoso(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Discerniente", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 20, Palabras = [ new() { Palabra = "De trato Fácil", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Compasivo(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Cauto(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Habla Directo", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 21, Palabras = [ new() { Palabra = "Evaluador(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Generoso(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Animado(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Persistente", Factor = "D", FactorMas = "D", FactorMenos = "D" } ] },
            new() { Numero = 22, Palabras = [ new() { Palabra = "Impulsivo(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Cuida los Detalles", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Enérgico(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Tranquilo(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 23, Palabras = [ new() { Palabra = "Sociable", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Sistemático(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Vigoroso(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Tolerante", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 24, Palabras = [ new() { Palabra = "Cautivador(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Contento(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Exigente", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Apegado(a) a las normas", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 25, Palabras = [ new() { Palabra = "Le agrada discutir", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Metódico(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Comedido(a)", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Desenvuelto(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" } ] },
            new() { Numero = 26, Palabras = [ new() { Palabra = "Jovial", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Preciso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Directo(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Ecuánime", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] },
            new() { Numero = 27, Palabras = [ new() { Palabra = "Inquieto(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Amable", Factor = "S", FactorMas = "S", FactorMenos = "S" }, new() { Palabra = "Elocuente", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Cuidadoso(a)", Factor = "C", FactorMas = "C", FactorMenos = "C" } ] },
            new() { Numero = 28, Palabras = [ new() { Palabra = "Prudente", Factor = "C", FactorMas = "C", FactorMenos = "C" }, new() { Palabra = "Pionero(a)", Factor = "D", FactorMas = "D", FactorMenos = "D" }, new() { Palabra = "Espontáneo(a)", Factor = "I", FactorMas = "I", FactorMenos = "I" }, new() { Palabra = "Colaborador", Factor = "S", FactorMas = "S", FactorMenos = "S" } ] }
        };

        var discPrueba = new PruebaCatalogo
        {
            Codigo = "DISC-HIALPESA",
            Titulo = "Sistema de Perfil Personal (Test DISC)",
            Descripcion = "Evaluación de perfil conductual basada en el modelo DISC (Dominancia, Influencia, Estabilidad, Cumplimiento).",
            TipoPrueba = TipoPrueba.DISC,
            MinutosSugeridos = 20,
            TotalItems = 28,
            Instrucciones = "En cada uno de los 28 grupos de palabras, marque una palabra en MÁS (+) que mejor lo describa y una en MENOS (-) que menos lo describa (no pueden ser la misma). Ejemplo: en [Entusiasta, Rápido, Lógico, Apacible], puede marcar 'Entusiasta' en MÁS y 'Apacible' en MENOS.",
            ContenidoEstructurado = gruposDisc
        };

        // 3. WAIS ANALOGIAS (18 pares con 6 alternativas cada uno)
        var analogiasItems = WaisPlantillaOficial.ObtenerAnalogias();

        var analogiasPrueba = new PruebaCatalogo
        {
            Codigo = "WAIS-ANALOGIAS",
            Titulo = "Prueba de Analogías Verbales (WAIS-IV)",
            Descripcion = "Evaluación de razonamiento verbal y capacidad de síntesis conceptual y categorización.",
            TipoPrueba = TipoPrueba.AnalogiasWAIS,
            MinutosSugeridos = 20,
            TotalItems = 18,
            Instrucciones = "Lea cada par de conceptos y seleccione la alternativa que mejor exprese en qué se parecen. Ejemplo: ¿En qué se parecen DOS y SIETE? -> 'Ambos son números'.",
            ContenidoEstructurado = analogiasItems
        };

        // 4. WAIS COMPRENSION (18 preguntas con 6 alternativas cada una)
        var comprensionItems = WaisPlantillaOficial.ObtenerComprension();

        var comprensionPrueba = new PruebaCatalogo
        {
            Codigo = "WAIS-COMPRENSION",
            Titulo = "Prueba de Comprensión y Juicio Social (WAIS-IV)",
            Descripcion = "Evaluación de juicio social, sentido común, comprensión de normas y resolución de situaciones cotidianas.",
            TipoPrueba = TipoPrueba.ComprensionWAIS,
            MinutosSugeridos = 25,
            TotalItems = 18,
            Instrucciones = "Lea atentamente cada pregunta de criterio y sentido común, y seleccione la alternativa que considere más adecuada. Ejemplo: ¿Por qué se usan semáforos? -> 'Para ordenar el tránsito y evitar accidentes'.",
            ContenidoEstructurado = comprensionItems
        };

        // 5. TEST DE WARTEGG (8 Cuadros)
        var warteggItems = new List<ItemWartegg>
        {
            new() { CuadroNumero = 1, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_1.png", DescripcionEstimulo = "Punto en el centro del cuadro" },
            new() { CuadroNumero = 2, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_2.png", DescripcionEstimulo = "Pequeña línea ondulada en la parte superior izquierda" },
            new() { CuadroNumero = 3, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_3.png", DescripcionEstimulo = "Tres líneas verticales crecientes" },
            new() { CuadroNumero = 4, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_4.png", DescripcionEstimulo = "Pequeño cuadro negro sólido en el cuadrante superior derecho" },
            new() { CuadroNumero = 5, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_5.png", DescripcionEstimulo = "Dos líneas rectas perpendiculares orientadas en diagonal" },
            new() { CuadroNumero = 6, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_6.png", DescripcionEstimulo = "Una línea horizontal y otra vertical separadas" },
            new() { CuadroNumero = 7, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_7.png", DescripcionEstimulo = "Curva punteada en la parte inferior derecha" },
            new() { CuadroNumero = 8, EstimuloImagenUrl = "/assets/pruebas/wartegg/cuadro_8.png", DescripcionEstimulo = "Arco curvo continuo en la parte media" }
        };

        var warteggPrueba = new PruebaCatalogo
        {
            Codigo = "WARTEGG-8",
            Titulo = "Test Proyectivo Gráfico de Wartegg (8 Campos)",
            Descripcion = "Evaluación proyectiva de aspectos psicodinámicos, actitud ante el medio y dinamismo personal.",
            TipoPrueba = TipoPrueba.Wartegg,
            MinutosSugeridos = 30,
            TotalItems = 8,
            Instrucciones = "En cada uno de los 8 recuadros encontrará un trazo o estímulo inicial. Complételo realizando el dibujo que desee utilizando el lienzo digital con el ratón o dedo. Para cada dibujo asígnele un título, indique el orden en que los realizó, y finalmente responda las 4 preguntas de preferencia.",
            ContenidoEstructurado = warteggItems
        };

        // 6. TEST DE INSTRUCCIONES COMPLEJAS (I.C. - Dr. Mariano Yela)
        var icItems = new List<ItemInstruccionCompleja>
        {
            new() { Fila = 1, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Incendios", FechaTexto = "2 Enero 1917", Fecha = new DateTime(1917, 1, 2) },
            new() { Fila = 2, CantidadTexto = "S/. 1000", Monto = 1000, ClaseSeguro = "Vida", FechaTexto = "22 Octubre 1916", Fecha = new DateTime(1916, 10, 22) },
            new() { Fila = 3, CantidadTexto = "S/. 4000", Monto = 4000, ClaseSeguro = "Accidentes", FechaTexto = "14 Setiembre 1916", Fecha = new DateTime(1916, 9, 14) },
            new() { Fila = 4, CantidadTexto = "S/. 2000", Monto = 2000, ClaseSeguro = "Vida", FechaTexto = "13 Noviembre 1917", Fecha = new DateTime(1917, 11, 13) },
            new() { Fila = 5, CantidadTexto = "S/. 4000", Monto = 4000, ClaseSeguro = "Incendios", FechaTexto = "17 Mayo 1917", Fecha = new DateTime(1917, 5, 17) },
            new() { Fila = 6, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Accidentes", FechaTexto = "12 Octubre 1916", Fecha = new DateTime(1916, 10, 12) },
            new() { Fila = 7, CantidadTexto = "S/. 5000", Monto = 5000, ClaseSeguro = "Vida", FechaTexto = "16 Febrero 1917", Fecha = new DateTime(1917, 2, 16) },
            new() { Fila = 8, CantidadTexto = "S/. 1000", Monto = 1000, ClaseSeguro = "Incendios", FechaTexto = "3 Agosto 1917", Fecha = new DateTime(1917, 8, 3) },
            new() { Fila = 9, CantidadTexto = "S/. 4000", Monto = 4000, ClaseSeguro = "Incendios", FechaTexto = "11 Agosto 1917", Fecha = new DateTime(1917, 8, 11) },
            new() { Fila = 10, CantidadTexto = "S/. 2000", Monto = 2000, ClaseSeguro = "Accidentes", FechaTexto = "21 Mayo 1916", Fecha = new DateTime(1916, 5, 21) },
            new() { Fila = 11, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Vida", FechaTexto = "9 Marzo 1916", Fecha = new DateTime(1916, 3, 9) },
            new() { Fila = 12, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Incendios", FechaTexto = "17 Julio 1917", Fecha = new DateTime(1917, 7, 17) },
            new() { Fila = 13, CantidadTexto = "S/. 1000", Monto = 1000, ClaseSeguro = "Accidentes", FechaTexto = "4 Julio 1917", Fecha = new DateTime(1917, 7, 4) },
            new() { Fila = 14, CantidadTexto = "S/. 1000", Monto = 1000, ClaseSeguro = "Vida", FechaTexto = "23 Noviembre 1917", Fecha = new DateTime(1917, 11, 23) },
            new() { Fila = 15, CantidadTexto = "S/. 5000", Monto = 5000, ClaseSeguro = "Vida", FechaTexto = "18 Abril 1916", Fecha = new DateTime(1916, 4, 18) },
            new() { Fila = 16, CantidadTexto = "S/. 2000", Monto = 2000, ClaseSeguro = "Accidentes", FechaTexto = "24 Diciembre 1917", Fecha = new DateTime(1917, 12, 24) },
            new() { Fila = 17, CantidadTexto = "S/. 5000", Monto = 5000, ClaseSeguro = "Accidentes", FechaTexto = "19 Abril 1916", Fecha = new DateTime(1916, 4, 19) },
            new() { Fila = 18, CantidadTexto = "S/. 2000", Monto = 2000, ClaseSeguro = "Vida", FechaTexto = "7 Diciembre 1917", Fecha = new DateTime(1917, 12, 7) },
            new() { Fila = 19, CantidadTexto = "S/. 4000", Monto = 4000, ClaseSeguro = "Incendios", FechaTexto = "26 Mayo 1916", Fecha = new DateTime(1916, 5, 26) },
            new() { Fila = 20, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Accidentes", FechaTexto = "6 Enero 1917", Fecha = new DateTime(1917, 1, 6) },
            new() { Fila = 21, CantidadTexto = "S/. 5000", Monto = 5000, ClaseSeguro = "Vida", FechaTexto = "29 Marzo 1916", Fecha = new DateTime(1916, 3, 29) },
            new() { Fila = 22, CantidadTexto = "S/. 3000", Monto = 3000, ClaseSeguro = "Vida", FechaTexto = "28 Julio 1916", Fecha = new DateTime(1916, 7, 28) },
            new() { Fila = 23, CantidadTexto = "S/. 4000", Monto = 4000, ClaseSeguro = "Accidentes", FechaTexto = "8 Febrero 1917", Fecha = new DateTime(1917, 2, 8) },
            new() { Fila = 24, CantidadTexto = "S/. 1000", Monto = 1000, ClaseSeguro = "Incendios", FechaTexto = "27 Julio 1916", Fecha = new DateTime(1916, 7, 27) },
            new() { Fila = 25, CantidadTexto = "S/. 2000", Monto = 2000, ClaseSeguro = "Accidentes", FechaTexto = "21 Enero 1917", Fecha = new DateTime(1917, 1, 21) }
        };

        var icPrueba = new PruebaCatalogo
        {
            Codigo = "INSTRUCCIONES-IC",
            Titulo = "Test de Instrucciones Complejas (I.C.)",
            Descripcion = "Evaluación de comprensión y ejecución exacta de órdenes escritas complejas bajo presión de tiempo (25 registros).",
            TipoPrueba = TipoPrueba.InstruccionesComplejas,
            MinutosSugeridos = 8,
            TotalItems = 25,
            Instrucciones = "Lea las 3 condiciones y marque (X) en la columna 1, 2 o 3 solo cuando la fila cumpla el seguro, monto y fecha indicados. Ejemplo: si una póliza es de 'Incendios' por 'S/. 3000' del '2 Enero 1917', cumple la Columna 1 (Incendios/Accidentes, S/ 1,500–4,500, 15/03/1916–10/05/1917) y la Columna 3.",
            ContenidoEstructurado = icItems
        };

        _catalogo[dominosPrueba.Codigo] = dominosPrueba;
        _catalogo[discPrueba.Codigo] = discPrueba;
        _catalogo[icPrueba.Codigo] = icPrueba;
        _catalogo[analogiasPrueba.Codigo] = analogiasPrueba;
        _catalogo[comprensionPrueba.Codigo] = comprensionPrueba;
    }
}
