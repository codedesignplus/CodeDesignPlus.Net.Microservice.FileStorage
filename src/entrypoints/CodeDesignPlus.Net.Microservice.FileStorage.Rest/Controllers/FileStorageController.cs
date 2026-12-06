using System.ComponentModel;
using CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Commands.DeactivateFileStorage;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Rest.Controllers;

/// <summary>
/// Files: upload a file, read its record, get a temporary link to it and download its content. Every file belongs to
/// the tenant of the request and lives in its own folder, so two files with the same name never overwrite each other.
/// </summary>
/// <remarks>
/// Keep only the identifier of the file: links to the storage expire, and the content is always reached through this
/// API.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
[Route("api/[controller]")]
[ApiController]
[Produces("application/json")]
[Description("Archivos")]
public class FileStorageController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Lists the files.
    /// </summary>
    /// <remarks>
    /// Lists the files of the tenant. Filter, sort and page with the query parameters. For example, the files that are
    /// still active: <c>filters=isActive=true</c>.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of files.</returns>
    [HttpGet]
    [Description("Consultar los archivos")]
    [ProducesResponseType<Pagination<FileStorageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFiles([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllFileStorageQuery(criteria), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets a file.
    /// </summary>
    /// <remarks>
    /// Returns the record of the file: its name, size, type and where it is stored. It does not return the content; use
    /// the download for that. A file that does not exist in the tenant is rejected with a 400.
    /// </remarks>
    /// <param name="id">The identifier of the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file.</returns>
    [HttpGet("{id}")]
    [Description("Consultar un archivo por id")]
    [ProducesResponseType<FileStorageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFileById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFileStorageByIdQuery(id);

        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets a temporary link to a file.
    /// </summary>
    /// <remarks>
    /// Returns the record of the file with a signed link in <c>metadata.signedUrl</c> of each copy, and the moment it
    /// expires in <c>metadata.signedUrlExpiration</c>. Anyone with the link can read the file until then, so do not
    /// store it or share it: ask for a new one when it expires. A file that is inactive or does not exist in the tenant is
    /// rejected with a 400.
    /// </remarks>
    /// <param name="id">The identifier of the file.</param>
    /// <param name="expirationMinutes">How long the link lasts, in minutes: from 1 to 60. By default, 5.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file, with its temporary link.</returns>
    [HttpGet("signed-url/{id}")]
    [Description("Obtener un enlace temporal a un archivo")]
    [ProducesResponseType<FileStorageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSignedUrlAsync(Guid id, [FromQuery] int expirationMinutes = 5, CancellationToken cancellationToken = default)
    {
        var query = new GetFileStorageWithSignedUrlsQuery(id, expirationMinutes);

        var result = await mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Downloads a file.
    /// </summary>
    /// <remarks>
    /// Returns the content of the file with its media type, under the name it was uploaded with (accents included, in
    /// <c>filename*</c> of <c>Content-Disposition</c>). With <c>viewInBrowser=true</c> the browser opens it, if it can
    /// show that type; otherwise it saves it. A file that is inactive or does not exist in the tenant is rejected with a
    /// 400.
    /// </remarks>
    /// <param name="id">The identifier of the file.</param>
    /// <param name="viewInBrowser">Whether the browser should show the file instead of saving it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The content of the file.</returns>
    [HttpGet("[action]/{id}")]
    [Description("Descargar un archivo")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(typeof(Stream), StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid id, [FromQuery] bool viewInBrowser, CancellationToken cancellationToken)
    {
        // El archivo sale del registro: los parámetros file y target que todavía manda el frontend se ignoran (pendings/168).
        var query = new DownloadQuery(id);

        var result = await mediator.Send(query, cancellationToken);

        // El nombre va codificado: Kestrel no escribe una cabecera con tildes y la descarga respondía 500 (pendings/526).
        Response.Headers.Append("Content-Disposition", DownloadContentDisposition.For(viewInBrowser, result.File.FullName));

        return File(result.Stream, result.File.Mime.MimeType);
    }

    /// <summary>
    /// Uploads a file.
    /// </summary>
    /// <remarks>
    /// Send the file as <c>multipart/form-data</c>, with the fields <c>id</c>, <c>target</c> and <c>renowned</c> before
    /// the part <c>file</c>. The file is stored in <c>{target}/{id}/</c> under its original name, which must have an
    /// extension of a known type. The client generates the identifier, so the request can be sent again safely after
    /// a network failure: the file is stored again in the same place and the record stays one.
    /// </remarks>
    /// <param name="data">The identifier and the folder of the file.</param>
    /// <param name="file">The file. It cannot be empty.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file was stored.</returns>
    [HttpPost("[action]")]
    [Description("Subir un archivo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Upload([FromForm] FileUploadDto data, IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var command = new CreateFileStorageCommand(data.Id, file.OpenReadStream(), file.FileName, data.Target, data.Renowned);

        await mediator.Send(command, cancellationToken);

        return Ok();
    }

    /// <summary>
    /// Deactivates a file.
    /// </summary>
    /// <remarks>
    /// The file stops being listed as active, and it can no longer be downloaded or linked; its content stays in the
    /// storage. Files shared by the platform can only be deactivated by whoever uploaded them. A file that does not exist
    /// in the tenant is rejected with a 400.
    /// </remarks>
    /// <param name="id">The identifier of the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file was deactivated.</returns>
    [HttpPatch("{id}/deactivate")]
    [Description("Desactivar un archivo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeactivateFileStorageCommand(id);

        await mediator.Send(command, cancellationToken);

        return NoContent();
    }
}
