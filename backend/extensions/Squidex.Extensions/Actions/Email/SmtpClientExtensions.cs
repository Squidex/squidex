// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Net;
using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Squidex.Hosting.Ssrf;

namespace Squidex.Extensions.Actions.Email;

internal static class SmtpClientExtensions
{
    public static async Task ConnectProtectedAsync(this SmtpClient smtpClient, string host, int port, SsrfOptions options,
        CancellationToken ct)
    {
        if (options.IsWhitelistedHost(host))
        {
            await smtpClient.ConnectAsync(host, port, cancellationToken: ct);
            return;
        }

        var addresses = await Dns.GetHostAddressesAsync(host, ct);

        if (addresses.Any(x => SsrfHelper.IsPrivateOrReservedIp(x, options.BlockedIpAddresses)))
        {
            throw new InvalidOperationException($"Connection blocked: '{host}' resolves to a private IP address.");
        }

        // Connect to the validated addresses, because another DNS lookup could return a different result.
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(addresses, port, ct);
            await smtpClient.ConnectAsync(socket, host, port, SecureSocketOptions.Auto, ct);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
