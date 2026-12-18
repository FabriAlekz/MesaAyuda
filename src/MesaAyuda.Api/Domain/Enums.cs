namespace MesaAyuda.Api.Domain;

public enum Rol { Solicitante = 1, Agente = 2, Supervisor = 3 }

public enum Prioridad { Baja = 1, Media = 2, Alta = 3, Critica = 4 }

public enum Categoria { Hardware = 1, Software = 2, Redes = 3, Accesos = 4, Otros = 5 }

public enum EstadoTicket { Abierto = 1, EnProgreso = 2, EnEspera = 3, Resuelto = 4, Cerrado = 5 }
