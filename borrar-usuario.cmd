@echo off
REM ============================================================
REM Borra un usuario de prueba (y sus dependencias) por correo.
REM Uso:  borrar-usuario.cmd correo@ejemplo.com
REM
REM Integridad referencial (FKs hacia AspNetUsers):
REM   * NoAction (BLOQUEAN el borrado -> hay que NULL antes):
REM       - Publicaciones.EliminadaPorId
REM       - Recursos.EliminadoPorId
REM       - Comentarios.ModeradoPorId  (defensivo)
REM   * Restrict -> DELETE explicito: Comentarios.UsuarioId
REM   * Cascade  -> automatico: UsuarioCompanias, HistorialContrasenas,
REM       InvitacionesActivacion, AspNetUserRoles/Claims/Logins/Tokens
REM   * SetNull  -> automatico (el contenido queda sin autor):
REM       Publicaciones.AutorId, Recursos.SubidoPorId,
REM       RevisionesPublicacion.RevisorId, ConfiguracionInstitucional.ActualizadoPorId
REM   * Sin FK (se preserva): RegistroAuditoria.UsuarioId, Descargas.UsuarioId
REM Todo se ejecuta dentro de una transaccion: si algo falla, no borra nada.
REM ============================================================
if "%~1"=="" (
    echo Uso: borrar-usuario.cmd correo@ejemplo.com
    exit /b 1
)
sqlcmd -S localhost -E -d ProyectoTCU -I -Q "SET NOCOUNT ON; DECLARE @id nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE NormalizedEmail = UPPER(N'%~1')); IF @id IS NULL BEGIN PRINT 'No existe un usuario con ese correo.'; RETURN; END; BEGIN TRY BEGIN TRAN; UPDATE Publicaciones SET EliminadaPorId = NULL WHERE EliminadaPorId = @id; UPDATE Recursos SET EliminadoPorId = NULL WHERE EliminadoPorId = @id; UPDATE Comentarios SET ModeradoPorId = NULL WHERE ModeradoPorId = @id; DELETE FROM Comentarios WHERE UsuarioId = @id; DELETE FROM InvitacionesActivacion WHERE UsuarioId = @id; DELETE FROM UsuarioCompanias WHERE UsuarioId = @id; DELETE FROM HistorialContrasenas WHERE UsuarioId = @id; DELETE FROM AspNetUserRoles WHERE UserId = @id; DELETE FROM AspNetUsers WHERE Id = @id; COMMIT; PRINT 'Usuario %~1 eliminado.'; END TRY BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'ERROR: no se elimino el usuario (transaccion revertida): ' + ERROR_MESSAGE(); END CATCH;"
