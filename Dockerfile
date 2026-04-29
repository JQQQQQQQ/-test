# 多阶段 Docker 构建
#
# 【最佳实践】
# 1. 多阶段构建：构建环境和运行环境分离，最终镜像更小更安全
# 2. 先复制 csproj 并 restore —— 利用 Docker 层缓存，依赖不变时跳过 restore
# 3. 使用 non-root 用户运行（安全加固）
# 4. 暴露端口声明，与 K8s/Docker Compose 配合

# ---- 阶段 1: 构建 ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先复制项目文件并 restore（利用 Docker 缓存层）
COPY *.sln .
COPY src/TodoApi/TodoApi.csproj src/TodoApi/
COPY tests/TodoApi.Tests/TodoApi.Tests.csproj tests/TodoApi.Tests/
RUN dotnet restore

# 复制全部源码并发布
COPY . .
RUN dotnet publish src/TodoApi/TodoApi.csproj -c Release -o /app/publish --no-restore

# ---- 阶段 2: 运行 ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# 【安全加固】使用非 root 用户
USER $APP_UID

COPY --from=build /app/publish .

# 声明端口（文档用途，实际端口由环境变量控制）
EXPOSE 8080

ENTRYPOINT ["dotnet", "TodoApi.dll"]
