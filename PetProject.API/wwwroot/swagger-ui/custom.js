window.addEventListener("load", () => {
    const container = document.createElement("div");

    container.style.cssText = `
    position: fixed;
    left: 15px;
    top: 50%;
    transform: translateY(-50%);
    z-index: 99999;
    display: flex;
    flex-direction: column;
    gap: 8px;
`;
    const roles = ["Buyer", "Seller", "Admin"];
    const buttons = [];

    for (const role of roles) {
        const button = document.createElement("button");
        buttons.push(button);
        button.textContent = `Login as ${role}`;
        button.style.cssText = "padding:8px 12px;cursor:pointer;";

        button.onclick = async () => {
            try {
                const response = await fetch(`/dev/auth/login-as/${role}`, {method: "POST"});

                if (!response.ok) {
                    throw new Error(`HTTP ${response.status}`);
                }

                buttons.forEach(b => {
                    b.style.backgroundColor = null;
                })
                button.style.backgroundColor = "green"



                const data = await response.json();
                window.ui.preauthorizeApiKey("Bearer", data.accessToken);
            } catch (error) {
                console.error("Development login failed:", error);
            }
        };

        container.appendChild(button);
    }
    document.body.appendChild(container);



    window.addEventListener('click', (event) => {
        const logoutBtn = event.target.closest('button.modal-btn.auth, button[aria-label="Remove authorization"]');

        if (logoutBtn) {
            buttons.forEach(b => {
                b.style.backgroundColor = null;
            })
        }
    }, true);

});