namespace MediaOrganizer.Application.DTOs.Workspaces;

/// <summary>v1.5 — PRD "Workspaces de trabajo".</summary>
public record WorkspaceDto(string Name, string File, bool IsActive);

public record WorkspacesInfoDto(string Active, List<WorkspaceDto> Workspaces);

public record CreateWorkspaceRequest(string Name);

public record ActivateWorkspaceRequest(string Name);

public record RenameWorkspaceRequest(string NuevoName);
