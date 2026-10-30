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

    roles.forEach(role => {
        const button = document.createElement("button");
        button.textContent = `Login as ${role}`;
        button.style.cssText = "padding:8px 12px;cursor:pointer;";

        button.onclick = async () => {
            try {
                const response = await fetch(`/dev/auth/login-as/${role}`, { method: "POST" });

                if (!response.ok) {
                    throw new Error(`HTTP ${response.status}`);
                }

                const data = await response.json();
                window.ui.preauthorizeApiKey("Bearer", data.accessToken);
            }
            catch (error) {
                console.error("Development login failed:", error);
            }
        };

        container.appendChild(button);
    });

    document.body.appendChild(container);
});