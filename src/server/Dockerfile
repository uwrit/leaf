FROM mcr.microsoft.com/dotnet/sdk:10.0

# The .NET 10 SDK image is Ubuntu-based and ships an "ubuntu" user with UID 1000.
# Remove it so "leaf" keeps UID 1000, as it had on the Debian-based .NET 8 image:
# containerize_leaf.sh mounts src/server from the host, and "dotnet run" must be
# able to write build output there.
RUN if id -u ubuntu >/dev/null 2>&1; then userdel --remove ubuntu; fi \
    && useradd --uid 1000 leaf  \
    && mkdir /home/leaf/        \
    && chown leaf /home/leaf/   \
    && groupadd leafg           \
    && usermod -a -G leafg leaf

COPY --chown=leaf:leafg . /app

VOLUME [ "/app", "/.keys", "/logs" ]
 
USER leaf
 
# Configure Environment Variables
ENV LEAF_JWT_CERT /.keys/cert.pem
ENV LEAF_JWT_KEY  /.keys/leaf.pfx
ENV SERILOG_DIR   /logs
ENV ASPNETCORE_URLS=http://0.0.0.0:5001
ENV DOTNET_RUNNING_IN_CONTAINER true
ENV DOTNET_USE_POLLING_FILE_WATCHER true
ENV NUGET_XMLDOC_MODE skip
 
WORKDIR /app/API
CMD [ "dotnet", "run" ]