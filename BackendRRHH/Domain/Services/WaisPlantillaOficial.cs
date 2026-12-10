using BackendRRHH.Application.DTOs;

namespace BackendRRHH.Domain.Services;

public static class WaisPlantillaOficial
{
    private static ItemWaisAlternativa Alt(int item, string id, string texto, int puntos)
        => new() { Id = $"{item}_{id}", Texto = texto, Puntos = puntos };

    /// <summary>
    /// Mezcla determinísticamente las 6 alternativas de cada ítem usando su número para evitar patrones fijos.
    /// </summary>
    private static List<ItemWaisAlternativa> Mezclar(int item, params ItemWaisAlternativa[] alts)
    {
        var lista = alts.ToList();
        var rng = new Random(20261206 + item * 97);
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }
        return lista;
    }

    public static List<ItemAnalogiaWais> ObtenerAnalogias() => new()
    {
        new()
        {
            Numero = 1, Concepto1 = "Tenedor", Concepto2 = "Cuchara",
            Alternativas = Mezclar(1,
                Alt(1, "a", "Cubiertos / Cubertería", 2),
                Alt(1, "b", "Instrumentos (utensilios) que sirven para comer", 2),
                Alt(1, "c", "Para comer", 1),
                Alt(1, "d", "Tienen mango", 1),
                Alt(1, "e", "Los dos se cogen con la mano", 0),
                Alt(1, "f", "Están hechos de metal (plástico)", 0))
        },
        new()
        {
            Numero = 2, Concepto1 = "Alcachofas", Concepto2 = "Espinacas",
            Alternativas = Mezclar(2,
                Alt(2, "a", "Hortalizas / Verduras / Vegetales", 2),
                Alt(2, "b", "Alimentos saludables (nutritivos) / Tienen vitaminas", 1),
                Alt(2, "c", "Se cocinan", 1),
                Alt(2, "d", "Son saludables (nutritivas) / Tienen vitaminas", 1),
                Alt(2, "e", "Legumbres", 0),
                Alt(2, "f", "Son del mismo color", 0))
        },
        new()
        {
            Numero = 3, Concepto1 = "Caballo", Concepto2 = "Tigre",
            Alternativas = Mezclar(3,
                Alt(3, "a", "Animales / Mamíferos / Cuadrúpedos", 2),
                Alt(3, "b", "Miembros del reino animal", 2),
                Alt(3, "c", "Tienen cuatro patas / Tienen cola", 1),
                Alt(3, "d", "Son rápidos (fuertes)", 1),
                Alt(3, "e", "Pertenecen a la misma especie", 0),
                Alt(3, "f", "Son salvajes / Viven en la naturaleza", 0))
        },
        new()
        {
            Numero = 4, Concepto1 = "Piano", Concepto2 = "Tambor",
            Alternativas = Mezclar(4,
                Alt(4, "a", "Instrumentos musicales (de percusión)", 2),
                Alt(4, "b", "Para hacer música / Para crear música", 2),
                Alt(4, "c", "Reproducen obras de arte", 1),
                Alt(4, "d", "Ambos se tocan con la mano", 1),
                Alt(4, "e", "Tienen ritmo", 0),
                Alt(4, "f", "Puedes golpearlos / tocarlos", 0))
        },
        new()
        {
            Numero = 5, Concepto1 = "Barco", Concepto2 = "Automóvil",
            Alternativas = Mezclar(5,
                Alt(5, "a", "Ambos sirven para transportar a gente", 2),
                Alt(5, "b", "Medios para viajar (ir de un sitio a otro)", 2),
                Alt(5, "c", "Para desplazarnos / Para moverse / Para viajar", 1),
                Alt(5, "d", "Los dos se mueven", 1),
                Alt(5, "e", "Tienen motor (ruedas / asientos)", 0),
                Alt(5, "f", "Necesitan gasolina (gasoil)", 0))
        },
        new()
        {
            Numero = 6, Concepto1 = "Calcetines", Concepto2 = "Zapatos",
            Alternativas = Mezclar(6,
                Alt(6, "a", "Para (cubren / se ponen en) los pies", 2),
                Alt(6, "b", "Ropa (calzado / prendas) para los pies", 2),
                Alt(6, "c", "Prenda de vestir / Ropa / Complementos", 1),
                Alt(6, "d", "Calzado", 1),
                Alt(6, "e", "Van juntos / Uno complementa al otro", 0),
                Alt(6, "f", "Los dos son marrones", 0))
        },
        new()
        {
            Numero = 7, Concepto1 = "Alegría", Concepto2 = "Miedo",
            Alternativas = Mezclar(7,
                Alt(7, "a", "Sentimientos del ser humano", 2),
                Alt(7, "b", "Emociones / Estados de ánimo", 2),
                Alt(7, "c", "Sensaciones", 1),
                Alt(7, "d", "Estados", 1),
                Alt(7, "e", "Lo que sientes cuando estás feliz", 0),
                Alt(7, "f", "Son opuestos / Lo contrario", 0))
        },
        new()
        {
            Numero = 8, Concepto1 = "Huevo", Concepto2 = "Semilla",
            Alternativas = Mezclar(8,
                Alt(8, "a", "Los dos son el origen de un ser vivo / Generan formas de vida", 2),
                Alt(8, "b", "Embriones", 2),
                Alt(8, "c", "Principio de algo / Nace algo", 1),
                Alt(8, "d", "Los dos producen algo / Para crear", 1),
                Alt(8, "e", "Los dos están en la naturaleza", 0),
                Alt(8, "f", "Uno se come y el otro se planta", 0))
        },
        new()
        {
            Numero = 9, Concepto1 = "Comida", Concepto2 = "Gasolina",
            Alternativas = Mezclar(9,
                Alt(9, "a", "Son fuentes (tipos / formas) de energía", 2),
                Alt(9, "b", "Dan (producen) energía", 2),
                Alt(9, "c", "Que permiten funcionar", 1),
                Alt(9, "d", "Necesidades / Necesarios", 1),
                Alt(9, "e", "Para viajes", 0),
                Alt(9, "f", "Para existir (vivir / sobrevivir)", 0))
        },
        new()
        {
            Numero = 10, Concepto1 = "Vapor", Concepto2 = "Niebla",
            Alternativas = Mezclar(10,
                Alt(10, "a", "Evaporación del agua", 2),
                Alt(10, "b", "Formas de agua / Diferentes estados del agua", 2),
                Alt(10, "c", "Humedad / Son húmedos", 1),
                Alt(10, "d", "Formas gaseosas / Gaseoso", 1),
                Alt(10, "e", "Humo / Se parecen al humo", 0),
                Alt(10, "f", "Son densos / Son blancos", 0))
        },
        new()
        {
            Numero = 11, Concepto1 = "Poema", Concepto2 = "Estatua",
            Alternativas = Mezclar(11,
                Alt(11, "a", "Obras (formas) de arte", 2),
                Alt(11, "b", "Creaciones (expresiones) artísticas", 2),
                Alt(11, "c", "Arte", 1),
                Alt(11, "d", "Formas de expresión", 1),
                Alt(11, "e", "Romántico", 0),
                Alt(11, "f", "De una estatua puedes escribir un poema", 0))
        },
        new()
        {
            Numero = 12, Concepto1 = "Ancla", Concepto2 = "Valla",
            Alternativas = Mezclar(12,
                Alt(12, "a", "Por seguridad / Elementos de seguridad", 2),
                Alt(12, "b", "Limitan (delimitan / restringen) el movimiento de las cosas", 2),
                Alt(12, "c", "Paran cosas / Evitan que algo se vaya", 1),
                Alt(12, "d", "Contienen algo / Sujetan algo / Impiden algo", 1),
                Alt(12, "e", "Sujetar / Sujeción", 0),
                Alt(12, "f", "Barreras", 0))
        },
        new()
        {
            Numero = 13, Concepto1 = "Cubo", Concepto2 = "Cilindro",
            Alternativas = Mezclar(13,
                Alt(13, "a", "Volúmenes / Formas volumétricas", 2),
                Alt(13, "b", "Formas (figuras) geométricas en 3 dimensiones (en el espacio)", 2),
                Alt(13, "c", "Formas (figuras / objetos) geométricas", 1),
                Alt(13, "d", "Geometría", 1),
                Alt(13, "e", "Formas / Figuras", 0),
                Alt(13, "f", "Matemáticas", 0))
        },
        new()
        {
            Numero = 14, Concepto1 = "Música", Concepto2 = "Marea",
            Alternativas = Mezclar(14,
                Alt(14, "a", "Rítmicas / Tienen ritmo", 2),
                Alt(14, "b", "Comportamiento ondulatorio / Tienen ondas", 2),
                Alt(14, "c", "Son relajantes (calmantes / tranquilizantes)", 1),
                Alt(14, "d", "Ondas sonoras", 1),
                Alt(14, "e", "Hacen ruido / Producen sonido", 0),
                Alt(14, "f", "Música de las ondas / Las olas suenan como la música", 0))
        },
        new()
        {
            Numero = 15, Concepto1 = "Sedentario", Concepto2 = "Nómada",
            Alternativas = Mezclar(15,
                Alt(15, "a", "Dos maneras de vivir en cuanto al hábitat", 2),
                Alt(15, "b", "Se refieren al hábitat y a la forma de vivir", 2),
                Alt(15, "c", "Modos (formas) de habitar", 1),
                Alt(15, "d", "Se refieren al hecho de desplazarse o no", 1),
                Alt(15, "e", "Estilo de vida", 0),
                Alt(15, "f", "Características de la vida del ser humano", 0))
        },
        new()
        {
            Numero = 16, Concepto1 = "Amigo", Concepto2 = "Enemigo",
            Alternativas = Mezclar(16,
                Alt(16, "a", "Personas que influyen en tu vida", 2),
                Alt(16, "b", "Personas hacia las que tienes fuertes sentimientos", 2),
                Alt(16, "c", "Sentimientos que tienes por alguien", 1),
                Alt(16, "d", "Tienes relación con ambos / Relaciones entre personas", 1),
                Alt(16, "e", "Personas / Individuos / Humanos", 0),
                Alt(16, "f", "Personas que conoces / Personas que conoces bien", 0))
        },
        new()
        {
            Numero = 17, Concepto1 = "Siempre", Concepto2 = "Nunca",
            Alternativas = Mezclar(17,
                Alt(17, "a", "Extremos de tiempo (frecuencia)", 2),
                Alt(17, "b", "Cosas definitivas", 2),
                Alt(17, "c", "Cosas eternas", 1),
                Alt(17, "d", "Relacionado con el tiempo", 1),
                Alt(17, "e", "Cuando ocurren las cosas", 0),
                Alt(17, "f", "Decisiones y acciones que toma la gente", 0))
        },
        new()
        {
            Numero = 18, Concepto1 = "Permitir", Concepto2 = "Prohibir",
            Alternativas = Mezclar(18,
                Alt(18, "a", "Formas (maneras) de ejercer la autoridad", 2),
                Alt(18, "b", "Maneras (formas) de controlar la conducta", 2),
                Alt(18, "c", "Métodos (maneras / formas) de guiar el comportamiento", 1),
                Alt(18, "d", "Reglas que orientan (guían) el comportamiento", 1),
                Alt(18, "e", "Reglas / Leyes / Normas", 0),
                Alt(18, "f", "Formas de disciplina", 0))
        }
    };

    public static List<ItemComprensionWais> ObtenerComprension() => new()
    {
        new()
        {
            Numero = 1, Pregunta = "¿Por qué la gente lleva reloj?",
            Alternativas = Mezclar(101,
                Alt(101, "a", "Para decir (saber) la hora", 2),
                Alt(101, "b", "Para llegar o estar a tiempo / Para no llegar tarde", 2),
                Alt(101, "c", "Para ir a la moda / Por estética", 1),
                Alt(101, "d", "Como accesorio (complemento / joya)", 1),
                Alt(101, "e", "Es un símbolo de estatus", 0),
                Alt(101, "f", "Son pesados (ligeros)", 0))
        },
        new()
        {
            Numero = 2, Pregunta = "¿Por qué lavamos la ropa?",
            Alternativas = Mezclar(102,
                Alt(102, "a", "Idea de limpieza (de quitar la suciedad)", 2),
                Alt(102, "b", "Higiene", 2),
                Alt(102, "c", "Para que no huela", 1),
                Alt(102, "d", "Para conservarla mejor", 1),
                Alt(102, "e", "Hacer la colada", 0),
                Alt(102, "f", "Es bueno", 0))
        },
        new()
        {
            Numero = 3, Pregunta = "¿Qué debe hacer usted si encuentra en la calle un sobre cerrado con la dirección escrita y el sello sin usar?",
            Alternativas = Mezclar(103,
                Alt(103, "a", "Echarlo a un buzón", 2),
                Alt(103, "b", "Mandarlo por correo", 2),
                Alt(103, "c", "Llevarlo a esa dirección / Llevarlo a la policía", 1),
                Alt(103, "d", "Devolverlo al remitente", 1),
                Alt(103, "e", "Dejarlo donde estaba / No tocarlo", 0),
                Alt(103, "f", "Tirarlo a la papelera", 0))
        },
        new()
        {
            Numero = 4, Pregunta = "¿Por qué nos interesamos, cada vez más, en las energías renovables?",
            Alternativas = Mezclar(104,
                Alt(104, "a", "Porque las energías tradicionales se agotan (son contaminantes)", 2),
                Alt(104, "b", "Porque el petróleo escasea", 2),
                Alt(104, "c", "Para no seguir malgastando los recursos naturales de la Tierra", 1),
                Alt(104, "d", "Porque la Tierra está enferma y hay que salvarla", 1),
                Alt(104, "e", "Para ahorrar", 0),
                Alt(104, "f", "Para ahorrar energía", 0))
        },
        new()
        {
            Numero = 5, Pregunta = "Dígame algunas razones por las que es importante que un país tenga buenas relaciones con otro país.",
            Alternativas = Mezclar(105,
                Alt(105, "a", "Mantener alianzas y la paz, y facilitar el comercio y apoyo mutuo", 2),
                Alt(105, "b", "Prevenir guerras y proporcionar asistencia en crisis o desastres", 2),
                Alt(105, "c", "Para no volver a la situación de guerras del pasado", 1),
                Alt(105, "d", "Mantener o formar alianzas / Mantener la paz", 1),
                Alt(105, "e", "Para compartir ideas", 0),
                Alt(105, "f", "Podemos necesitar algo en el futuro", 0))
        },
        new()
        {
            Numero = 6, Pregunta = "¿Qué interés puede tener un inventor en patentar una idea?",
            Alternativas = Mezclar(106,
                Alt(106, "a", "Para evitar que copien (plagien) una idea", 2),
                Alt(106, "b", "Para que no roben (se apropien de) un invento", 2),
                Alt(106, "c", "Para obtener beneficios / Para hacerse rico", 1),
                Alt(106, "d", "Para ser reconocido por su trabajo / Para ser reconocido", 1),
                Alt(106, "e", "Para ser famoso", 0),
                Alt(106, "f", "Para solucionar algo", 0))
        },
        new()
        {
            Numero = 7, Pregunta = "¿Por qué hay museos?",
            Alternativas = Mezclar(107,
                Alt(107, "a", "Para exponer (preservar / mostrar / presentar) las piezas", 2),
                Alt(107, "b", "Para conservar el patrimonio", 2),
                Alt(107, "c", "Para ver (poner) objetos antiguos (raros / de valor)", 1),
                Alt(107, "d", "Para ver qué había en el pasado / para recordar la historia", 1),
                Alt(107, "e", "Para la historia", 0),
                Alt(107, "f", "Para mostrar la importancia de los objetos", 0))
        },
        new()
        {
            Numero = 8, Pregunta = "¿Por qué se necesita receta para comprar ciertos medicamentos?",
            Alternativas = Mezclar(108,
                Alt(108, "a", "Porque pueden hacerte daño", 2),
                Alt(108, "b", "Porque puedes tomar una dosis inadecuada", 2),
                Alt(108, "c", "Los medicamentos son peligrosos", 1),
                Alt(108, "d", "Algunos crean adicción", 1),
                Alt(108, "e", "Por ley / El gobierno lo exige", 0),
                Alt(108, "f", "Para estar seguros de que estamos tomando lo correcto", 0))
        },
        new()
        {
            Numero = 9, Pregunta = "¿Por qué fue importante, para las civilizaciones, la creación de la escritura?",
            Alternativas = Mezclar(109,
                Alt(109, "a", "Ha permitido conservar los vestigios y la memoria", 2),
                Alt(109, "b", "Para dejar una prueba tangible de su existencia", 2),
                Alt(109, "c", "Para escribir lo que sucede", 1),
                Alt(109, "d", "Permite evolucionar / Permite el desarrollo de las civilizaciones", 1),
                Alt(109, "e", "Para expresarse (entenderse)", 0),
                Alt(109, "f", "Para conservar", 0))
        },
        new()
        {
            Numero = 10, Pregunta = "¿Por qué es importante, para la mayoría de la gente, tener amigos?",
            Alternativas = Mezclar(110,
                Alt(110, "a", "Por apoyo emocional e intimidad, y para tener compañía social", 2),
                Alt(110, "b", "Porque se tiene con quien contar y compartir actividades e intereses", 2),
                Alt(110, "c", "Para ser feliz se necesita compañía", 1),
                Alt(110, "d", "Es una necesidad humana / Propia de nuestra naturaleza", 1),
                Alt(110, "e", "La amistad es importante", 0),
                Alt(110, "f", "Es mejor que la familia", 0))
        },
        new()
        {
            Numero = 11, Pregunta = "Dígame algunas razones por las que algunas personas piensan que deberíamos explorar el espacio.",
            Alternativas = Mezclar(111,
                Alt(111, "a", "Buscar otros lugares de vida y hacer avanzar la ciencia y tecnología", 2),
                Alt(111, "b", "Buscar alternativas fuera de la Tierra y otras formas de vida", 2),
                Alt(111, "c", "Para saber si es posible vivir fuera de la Tierra", 1),
                Alt(111, "d", "Para saber si existen los extraterrestres", 1),
                Alt(111, "e", "Pérdida de tiempo y dinero", 0),
                Alt(111, "f", "Dar a los astronautas trabajo", 0))
        },
        new()
        {
            Numero = 12, Pregunta = "¿Por qué es importante el estudio de la historia?",
            Alternativas = Mezclar(112,
                Alt(112, "a", "Aprender del pasado para el futuro y comprender nuestra sociedad", 2),
                Alt(112, "b", "Aplicar lo aprendido del pasado y conocer nuestros orígenes", 2),
                Alt(112, "c", "Aplicar lo que se aprende del pasado, al presente y al futuro", 1),
                Alt(112, "d", "Conocer tus ancestros", 1),
                Alt(112, "e", "Para conocerla", 0),
                Alt(112, "f", "Para sentirse más completo", 0))
        },
        new()
        {
            Numero = 13, Pregunta = "¿Por qué exige el Estado que algunos profesionales obtengan un título antes de ofrecer sus servicios al público?",
            Alternativas = Mezclar(113,
                Alt(113, "a", "Para proteger al público y asegurar su cualificación profesional", 2),
                Alt(113, "b", "Para no hacer daño y garantizar que poseen los conocimientos necesarios", 2),
                Alt(113, "c", "Para no hacer daño a las personas", 1),
                Alt(113, "d", "Para estar seguro de que harán bien su trabajo", 1),
                Alt(113, "e", "Para que no se hagan negocios fraudulentos", 0),
                Alt(113, "f", "Para hacerlo legal", 0))
        },
        new()
        {
            Numero = 14, Pregunta = "¿Qué quiere decir el proverbio «Si te caes siete veces, levántate ocho»?",
            Alternativas = Mezclar(114,
                Alt(114, "a", "Seguir intentándolo a pesar de los errores", 2),
                Alt(114, "b", "Incluso si las cosas van mal continúa hacia delante", 2),
                Alt(114, "c", "Aprender de los errores", 1),
                Alt(114, "d", "Seguir intentándolo", 1),
                Alt(114, "e", "Si te caes, levántate", 0),
                Alt(114, "f", "Pon la otra mejilla", 0))
        },
        new()
        {
            Numero = 15, Pregunta = "¿Por qué algunas personas piensan que es importante proteger a los animales en peligro de extinción?",
            Alternativas = Mezclar(115,
                Alt(115, "a", "Mantener el balance natural (el ciclo de vida / la cadena alimentaria)", 2),
                Alt(115, "b", "Cuando unas especies mueren afectan a otras", 2),
                Alt(115, "c", "Mantener las formas de vida (biodiversidad)", 1),
                Alt(115, "d", "No puedes destruir una especie", 1),
                Alt(115, "e", "No queremos que mueran", 0),
                Alt(115, "f", "Debemos aprender de los animales", 0))
        },
        new()
        {
            Numero = 16, Pregunta = "¿Por qué cuesta más un terreno en la ciudad que en el campo?",
            Alternativas = Mezclar(116,
                Alt(116, "a", "Ley de la oferta y la demanda", 2),
                Alt(116, "b", "Porque hay menos terreno y la gente lo quiere más", 2),
                Alt(116, "c", "Escasea en la ciudad / Mayor demanda del terreno de la ciudad", 1),
                Alt(116, "d", "Porque hay más ventajas en la ciudad: teatros, tiendas, transportes...", 1),
                Alt(116, "e", "Hay más cosas en la ciudad", 0),
                Alt(116, "f", "Es más difícil vivir en la ciudad", 0))
        },
        new()
        {
            Numero = 17, Pregunta = "Dígame algunas razones por las que conviene que haya un régimen de libertad condicional.",
            Alternativas = Mezclar(117,
                Alt(117, "a", "Recompensar la buena conducta y favorecer la reinserción social", 2),
                Alt(117, "b", "Dar segunda oportunidad tras buena conducta y mantener seguimiento", 2),
                Alt(117, "c", "Porque han demostrado una buena conducta", 1),
                Alt(117, "d", "Para recompensar la buena conducta de los presos", 1),
                Alt(117, "e", "Vaciar las cárceles", 0),
                Alt(117, "f", "Dejar que salgan antes", 0))
        },
        new()
        {
            Numero = 18, Pregunta = "¿Qué quiere decir el refrán «Una golondrina no hace verano»?",
            Alternativas = Mezclar(118,
                Alt(118, "a", "No se puede predecir por una simple experiencia", 2),
                Alt(118, "b", "Un caso no hace la regla", 2),
                Alt(118, "c", "Porque hagas una cosa bien no significa que todo lo vayas a hacer bien", 1),
                Alt(118, "d", "Una sola cosa no lo hace todo", 1),
                Alt(118, "e", "No hay que creer todo lo que ves", 0),
                Alt(118, "f", "Para hacer fuerza, se tienen que juntar las personas", 0))
        }
    };
}
