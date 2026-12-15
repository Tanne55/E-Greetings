using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace EGreetings.Web.Services;

/// <summary>
/// Kho ảnh. Giá trị trả về từ SaveAsync là "khoá" được lưu vào CSDL:
/// bắt đầu bằng "/" là file nằm trong wwwroot, còn lại là đối tượng trên Cloudflare R2.
/// Nhờ vậy ảnh cũ vẫn xem được sau khi chuyển từ ổ đĩa sang R2.
/// </summary>
public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string folder, string extension);
    Task<byte[]?> ReadAsync(string key);
    Task DeleteAsync(string key);
    string Url(string key);
}

/// <summary>Lưu ảnh vào wwwroot/uploads.</summary>
public class LocalFileStorage(IWebHostEnvironment env) : IFileStorage
{
    private const string UploadPrefix = "/uploads/";

    public virtual async Task<string> SaveAsync(Stream content, string folder, string extension)
    {
        // Đổi tên thành GUID để không trùng và không dùng tên do người dùng đặt
        var key = $"{UploadPrefix}{folder}/{Guid.NewGuid():N}{extension}";
        var path = FullPath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file);
        return key;
    }

    /// <summary>Trả về null khi không còn file, để email vẫn gửi được dù thiếu ảnh.</summary>
    public virtual async Task<byte[]?> ReadAsync(string key)
    {
        var path = FullPath(key);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
    }

    public virtual Task DeleteAsync(string key)
    {
        // Chỉ xóa ảnh tải lên, không đụng ảnh mẫu đi kèm mã nguồn
        if (key.StartsWith(UploadPrefix)) File.Delete(FullPath(key));
        return Task.CompletedTask;
    }

    public virtual string Url(string key) => key;

    private string FullPath(string key) => Path.Combine(env.WebRootPath, key.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
}

/// <summary>Kho ảnh bên ngoài (R2) không lưu được: sai cấu hình, mất mạng hoặc dịch vụ lỗi.</summary>
public class StorageException(string message, Exception inner) : Exception(message, inner);

/// <summary>Lưu ảnh lên Cloudflare R2 qua giao thức S3. Ảnh cũ trên ổ đĩa vẫn do lớp cha xử lý.</summary>
public class R2FileStorage : LocalFileStorage
{
    private readonly AmazonS3Client _client;
    private readonly string _bucket;

    public R2FileStorage(IWebHostEnvironment env, IOptions<R2Options> options) : base(env)
    {
        var o = options.Value;
        _bucket = o.Bucket!;
        _client = new AmazonS3Client(new BasicAWSCredentials(o.AccessKeyId, o.SecretAccessKey), new AmazonS3Config
        {
            ServiceURL = $"https://{o.Account}.r2.cloudflarestorage.com",
            AuthenticationRegion = "auto"
        });
    }

    public override async Task<string> SaveAsync(Stream content, string folder, string extension)
    {
        var key = $"{folder}/{Guid.NewGuid():N}{extension}";
        try
        {
            await _client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _bucket, Key = key, InputStream = content, AutoCloseStream = false,
                ContentType = extension == ".png" ? "image/png" : "image/jpeg",
                // R2 chưa hỗ trợ hai cơ chế ký và kiểm tra dữ liệu mặc định của SDK
                DisablePayloadSigning = true, DisableDefaultChecksumValidation = true
            });
        }
        catch (Exception e) when (e is AmazonServiceException or HttpRequestException or IOException or TaskCanceledException)
        {
            // Sai Account ID thì Cloudflare từ chối ngay lúc bắt tay TLS; sai khoá thì trả 403
            throw new StorageException($"Không lưu được ảnh lên R2 (bucket {_bucket})", e);
        }
        return key;
    }

    /// <summary>Đường dẫn bắt đầu bằng / là ảnh trên ổ đĩa (ảnh mẫu đi kèm, ảnh tải lên trước khi dùng R2).</summary>
    public override async Task<byte[]?> ReadAsync(string key)
    {
        if (key.StartsWith('/')) return await base.ReadAsync(key);
        try
        {
            using var response = await _client.GetObjectAsync(_bucket, key);
            using var buffer = new MemoryStream();
            await response.ResponseStream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
        catch (AmazonS3Exception e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    /// <summary>Ảnh trên ổ đĩa do lớp cha xóa, còn lại xóa trên R2.</summary>
    public override Task DeleteAsync(string key) =>
        key.StartsWith('/') ? base.DeleteAsync(key) : _client.DeleteObjectAsync(_bucket, key);

    /// <summary>Đường dẫn có chữ ký, hết hạn sau 1 giờ, nên bucket không cần mở công khai.</summary>
    public override string Url(string key) => key.StartsWith('/') ? key : _client.GetPreSignedURL(new GetPreSignedUrlRequest
    {
        BucketName = _bucket, Key = key, Expires = DateTime.UtcNow.AddHours(1), Verb = HttpVerb.GET
    });
}

/// <summary>Kiểm tra ảnh tải lên: JPG hoặc PNG, tối đa 2 MB, nội dung thật sự là ảnh.</summary>
public static class ImageUpload
{
    public const long MaxBytes = 2 * 1024 * 1024;

    /// <summary>Trả về đuôi file chuẩn, hoặc thông báo lỗi để hiện cạnh ô chọn ảnh.</summary>
    public static async Task<(string? Extension, string? Error)> CheckAsync(IFormFile file)
    {
        if (file.Length > MaxBytes) return (null, "Ảnh lớn hơn 2 MB.");
        var name = Path.GetExtension(file.FileName).ToLowerInvariant();
        // Đọc các byte đầu: đuôi file có thể bị đổi tên, chữ ký thì không
        var head = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
        if (read == 8 && name is ".jpg" or ".jpeg" && head is [0xFF, 0xD8, 0xFF, ..]) return (".jpg", null);
        if (read == 8 && name == ".png" && head is [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) return (".png", null);
        return (null, "Chỉ nhận ảnh JPG hoặc PNG.");
    }
}
