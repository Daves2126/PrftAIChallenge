# PrftAIChallenge

This project is built using .NET 9.0 and contains multiple components:
- PrftAIChallenge: Main web application
- PrftAIChallenge.Infrastructure: Infrastructure components
- PrftAIChallenge.Console: Console application (planned)

## Docker Build

The project includes a Dockerfile for containerization. To build the Docker image locally:

```bash
docker build -t prftaichallenge -f PrftAIChallenge/Dockerfile .
```

To run the container:

```bash
docker run -p 8080:8080 prftaichallenge
```

## GitHub Actions

This repository includes a GitHub Actions workflow that automatically builds and pushes Docker images to DockerHub when changes are pushed to the main branch or when new tags are created.

### Setup

To enable the GitHub Actions workflow for DockerHub integration:

1. Create a DockerHub account if you don't already have one
2. Generate a DockerHub access token:
   - Go to DockerHub > Account Settings > Security
   - Click "New Access Token"
   - Give it a name and set scope to "Read & Write"
   - Copy the generated token

3. Add the following secrets to your GitHub repository:
   - `DOCKERHUB_USERNAME`: Your DockerHub username
   - `DOCKERHUB_TOKEN`: The access token you generated

The workflow will automatically:
- Build the Docker image on every push to the main branch
- Push the image to DockerHub with appropriate tags
- Sign the image using Cosign for security

### Workflow Details

The workflow uses:
- `docker/metadata-action` to extract Docker image metadata
- `docker/build-push-action` to build and push the image
- `cosign` to sign the published images