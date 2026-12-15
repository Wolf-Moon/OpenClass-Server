interface Window {
  OpenClassPopups?: {
    register(element: HTMLElement): HTMLElement;
    showModal(dialog: HTMLDialogElement): void;
    current(): HTMLElement | null;
  };
}
