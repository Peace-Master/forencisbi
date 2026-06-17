namespace ForensicPlatform.Infrastructure.Services.Email;

public record EmailAttachment(string FileName, byte[] Content, string ContentType);
